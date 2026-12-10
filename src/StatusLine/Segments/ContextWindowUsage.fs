module StatusLine.Segments.ContextWindowUsage

open StatusLine.Types.App
open StatusLine.Types.Context

let private brailles = [| " "; "⣀"; "⣄"; "⣤"; "⣦"; "⣶"; "⣷"; "⣿" |]

let formatBar usedPercentage =
    let clamped = System.Math.Clamp(usedPercentage, 0, 100)

    if clamped = 100 then
        brailles[brailles.Length - 1] |> String.replicate 10
    else
        let fullCount = clamped / 10
        let remainder = clamped % 10
        let partialIndex = float (remainder * brailles.Length) / 10.0 |> int

        (brailles[brailles.Length - 1] |> String.replicate fullCount)
        + brailles[partialIndex]
        + (brailles[0] |> String.replicate (10 - 1 - fullCount))

/// Formats a token count compactly: as is below 1,000, in whole `k` below 1,000,000,
/// and in `M` with one decimal place (trailing `.0` dropped) from 1,000,000.
/// Fractions are truncated so the display never overstates the count.
let formatTokens (tokens: int) =
    if tokens < 1_000 then
        string tokens
    elif tokens < 1_000_000 then
        sprintf "%dk" (tokens / 1_000)
    else
        let tenths = tokens / 100_000

        if tenths % 10 = 0 then
            sprintf "%dM" (tenths / 10)
        else
            sprintf "%d.%dM" (tenths / 10) (tenths % 10)

/// The default (`auto`) auto-compact window on models with a native 1M context window.
let private defaultAutoCompactWindow = 400_000

/// Below this percentage, a window derived from `used_percentage` is too inaccurate to show
/// (about ±2.5% at 20%, ±10% at 5%).
let private minUsageToEstimate = 20

/// The window `used_percentage` is measured against.
type WindowSize =
    /// A known window size that agrees with `used_percentage`, or the model's window when there is
    /// no percentage to check it against.
    | Exact of int
    /// Derived back from `used_percentage`, which is rounded to a whole number.
    | Estimated of int
    /// Matches no known window, and the percentage is too small to derive one from.
    | Unknown

/// Since Claude Code v2.1.336, `used_percentage` is measured against the auto-compact window,
/// while `context_window_size` stays the model's full window. The auto-compact window is not part of
/// the input, so it has to be inferred. At low usage, a custom window can round to the same
/// percentage as a known one and be mistaken for it.
/// See https://github.com/anthropics/claude-code/issues/114812
let resolveWindowSize (contextWindow: ContextWindow) : WindowSize =
    let tokens = float contextWindow.TotalInputTokens
    let modelWindow = contextWindow.ContextWindowSize

    match contextWindow.UsedPercentage with
    | None -> Exact modelWindow
    | Some usage ->
        let agrees window =
            min 100.0 (System.Math.Round(tokens * 100.0 / float window, System.MidpointRounding.AwayFromZero)) =
                float usage

        if agrees modelWindow then
            Exact modelWindow
        elif defaultAutoCompactWindow < modelWindow && agrees defaultAutoCompactWindow then
            Exact defaultAutoCompactWindow
        elif usage <= 0 then
            Exact modelWindow
        elif usage < minUsageToEstimate then
            Unknown
        else
            // Rounded to 10k because the lower digits are noise.
            let tenThousands =
                System.Math.Round(tokens * 100.0 / float usage / 10_000.0, System.MidpointRounding.AwayFromZero)

            Estimated(min (int tenThousands * 10_000) modelWindow)

let format (contextWindow: ContextWindow) : Segment option =
    let usage = defaultArg contextWindow.UsedPercentage 0
    let percentage = sprintf "%d%%" usage
    let bar = formatBar usage
    let color = StatusLine.Utils.Color.percentageToColor (float usage)

    // TotalInputTokens is 0 before the first API response; omit the token counts until then.
    let tokens =
        if contextWindow.TotalInputTokens > 0 && contextWindow.ContextWindowSize > 0 then
            let windowSize =
                match resolveWindowSize contextWindow with
                | Exact size -> formatTokens size
                | Estimated size -> "~" + formatTokens size
                | Unknown -> "-"

            sprintf " (%s/%s)" (formatTokens contextWindow.TotalInputTokens) windowSize
        else
            ""

    [
        { Text = "ctx "; Color = None }
        {
            Text = sprintf "%s %s%s" bar percentage tokens
            Color = Some color
        }
    ]
    |> Some
