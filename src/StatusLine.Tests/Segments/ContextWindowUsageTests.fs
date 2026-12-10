namespace StatusLine.Tests.Segments.ContextWindowUsageTests

open Xunit
open FsUnit.Xunit
open StatusLine.Types.Context
open StatusLine.Segments.ContextWindowUsage

module FormatBar =

    [<Fact>]
    let ``0%のときバーが全て空白になる`` () =
        formatBar 0 |> should equal "          "

    [<Fact>]
    let ``100%のときバーが全て⣿になる`` () =
        formatBar 100 |> should equal "⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿"

    [<Fact>]
    let ``50%のとき前半5個が⣿で後半5個が空白になる`` () =
        formatBar 50 |> should equal "⣿⣿⣿⣿⣿     "

    [<Fact>]
    let ``25%のとき部分ブロックを含むバーを返す`` () =
        formatBar 25 |> should equal "⣿⣿⣦       "

    [<Fact>]
    let ``バーの長さが常に10文字になる`` () =
        for p in 0..100 do
            (formatBar p).Length |> should equal 10

    [<Fact>]
    let ``負の値は0にクランプされる`` () =
        formatBar -10 |> should equal (formatBar 0)

    [<Fact>]
    let ``100超の値は100にクランプされる`` () =
        formatBar 120 |> should equal (formatBar 100)

module FormatTokens =

    [<Theory>]
    [<InlineData(0, "0")>]
    [<InlineData(999, "999")>]
    let ``1000未満はそのまま表示する`` (tokens: int, expected: string) =
        formatTokens tokens |> should equal expected

    [<Theory>]
    [<InlineData(1_000, "1k")>]
    [<InlineData(120_456, "120k")>]
    [<InlineData(200_000, "200k")>]
    [<InlineData(999_999, "999k")>]
    let ``1000以上はkの単位で整数に切り捨てて表示する`` (tokens: int, expected: string) =
        formatTokens tokens |> should equal expected

    [<Theory>]
    [<InlineData(1_250_000, "1.2M")>]
    [<InlineData(1_099_999, "1M")>]
    let ``1000000以上はMの単位で小数1桁に切り捨てて表示する`` (tokens: int, expected: string) =
        formatTokens tokens |> should equal expected

    [<Theory>]
    [<InlineData(1_000_000, "1M")>]
    [<InlineData(2_000_000, "2M")>]
    let ``Mの小数部が0のときは整数で表示する`` (tokens: int, expected: string) =
        formatTokens tokens |> should equal expected

module ResolveWindowSize =

    let private resolve totalInputTokens contextWindowSize usedPercentage =
        resolveWindowSize {
            TotalInputTokens = totalInputTokens
            TotalOutputTokens = 0
            ContextWindowSize = contextWindowSize
            UsedPercentage = usedPercentage
            RemainingPercentage = None
            CurrentUsage = None
        }

    [<Theory>]
    // モデルの最大値が基準 (auto-compact 無効、v2.1.336 より前)
    [<InlineData(200_000, 1_000_000, 20, 1_000_000)>]
    [<InlineData(100_000, 200_000, 50, 200_000)>]
    // 既定の auto (400k) が基準
    [<InlineData(200_000, 1_000_000, 50, 400_000)>]
    [<InlineData(184_378, 1_000_000, 46, 400_000)>]
    [<InlineData(20_000, 1_000_000, 5, 400_000)>]
    [<InlineData(410_000, 1_000_000, 100, 400_000)>]
    let ``割合が既知のウィンドウと一致するときはその値を返す``
        (totalInputTokens: int, contextWindowSize: int, usedPercentage: int, expected: int)
        =
        resolve totalInputTokens contextWindowSize (Some usedPercentage)
        |> should equal (Exact expected)

    [<Theory>]
    // 中間値は agrees と同じく AwayFromZero で丸める (465_000 → 470k)
    [<InlineData(93_000, 1_000_000, 20, 470_000)>]
    [<InlineData(139_877, 1_000_000, 30, 470_000)>]
    [<InlineData(150_000, 1_000_000, 75, 200_000)>]
    let ``どのウィンドウとも一致しないときは逆算して10k単位に丸めた推定値を返す``
        (totalInputTokens: int, contextWindowSize: int, usedPercentage: int, expected: int)
        =
        resolve totalInputTokens contextWindowSize (Some usedPercentage)
        |> should equal (Estimated expected)

    [<Theory>]
    [<InlineData(82_878, 18)>]
    [<InlineData(94_000, 19)>]
    let ``どのウィンドウとも一致せず使用率が20%未満のときはUnknownを返す`` (totalInputTokens: int, usedPercentage: int) =
        resolve totalInputTokens 1_000_000 (Some usedPercentage) |> should equal Unknown

    [<Fact>]
    let ``推定値はモデルの最大値を超えない`` () =
        resolve 199_000 205_000 (Some 90) |> should equal (Estimated 205_000)

    [<Theory>]
    [<InlineData(200_000, null)>]
    [<InlineData(50_000, 0)>]
    let ``UsedPercentageから逆算できないときはContextWindowSizeを返す``
        (totalInputTokens: int, usedPercentage: System.Nullable<int>)
        =
        resolve totalInputTokens 1_000_000 (Option.ofNullable usedPercentage)
        |> should equal (Exact 1_000_000)

module Format =

    let private makeContextWindowWith totalInputTokens contextWindowSize usedPercentage = {
        TotalInputTokens = totalInputTokens
        TotalOutputTokens = 0
        ContextWindowSize = contextWindowSize
        UsedPercentage = usedPercentage
        RemainingPercentage = None
        CurrentUsage = None
    }

    let private makeContextWindow usedPercentage =
        makeContextWindowWith 0 200000 usedPercentage

    [<Fact>]
    let ``Noneのとき0%を表示する`` () =
        let seg = format (makeContextWindow None)
        seg.IsSome |> should be True
        (seg.Value |> List.last).Text |> should equal "           0%"

    [<Fact>]
    let ``NoneとSome0が同一の結果を返す`` () =
        format (makeContextWindow None)
        |> should equal (format (makeContextWindow (Some 0)))

    [<Fact>]
    let ``UsedPercentageがSomeのときセグメントを返す`` () =
        let seg = format (makeContextWindow (Some 50))
        seg.IsSome |> should be True
        seg.Value |> List.length |> should equal 2
        (seg.Value |> List.last).Text |> should equal "⣿⣿⣿⣿⣿      50%"

    [<Fact>]
    let ``先頭に無色のctxプレフィックスを付ける`` () =
        let head = (format (makeContextWindow (Some 50))).Value |> List.head
        head.Text |> should equal "ctx "
        head.Color |> should equal None

    [<Fact>]
    let ``0%のとき緑色を返す`` () =
        let span = (format (makeContextWindow (Some 0))).Value |> List.last
        int span.Color.Value.R |> should equal 0
        int span.Color.Value.G |> should equal 255
        int span.Color.Value.B |> should equal 0

    [<Fact>]
    let ``100%のとき赤色を返す`` () =
        let span = (format (makeContextWindow (Some 100))).Value |> List.last
        int span.Color.Value.R |> should equal 255
        int span.Color.Value.G |> should equal 0
        int span.Color.Value.B |> should equal 0

    [<Fact>]
    let ``使用量と上限のトークン数を括弧内に表示する`` () =
        let seg = format (makeContextWindowWith 120_000 1_000_000 (Some 12))
        (seg.Value |> List.last).Text |> should equal "⣿⣀         12% (120k/1M)"

    [<Fact>]
    let ``上限にはauto-compact windowを表示する`` () =
        let seg = format (makeContextWindowWith 200_000 1_000_000 (Some 50))
        (seg.Value |> List.last).Text |> should equal "⣿⣿⣿⣿⣿      50% (200k/400k)"

    [<Fact>]
    let ``上限が推定値のときは~を付けて表示する`` () =
        let seg = format (makeContextWindowWith 139_877 1_000_000 (Some 30))
        (seg.Value |> List.last).Text |> should equal "⣿⣿⣿        30% (139k/~470k)"

    [<Fact>]
    let ``上限が不明のときは-を表示する`` () =
        let seg = format (makeContextWindowWith 82_878 1_000_000 (Some 18))
        (seg.Value |> List.last).Text |> should equal "⣿⣷         18% (82k/-)"

    [<Fact>]
    let ``トークン数は%と同じ色のスパンに含まれる`` () =
        let seg = format (makeContextWindowWith 120_000 1_000_000 (Some 12))
        seg.Value |> List.length |> should equal 2

        (seg.Value |> List.last).Color
        |> should equal (Some(StatusLine.Utils.Color.percentageToColor 12.0))

    [<Fact>]
    let ``TotalInputTokensが0のとき括弧ごと省く`` () =
        let seg = format (makeContextWindowWith 0 200_000 (Some 0))
        (seg.Value |> List.last).Text |> should equal "           0%"

    [<Fact>]
    let ``ContextWindowSizeが0のとき括弧ごと省く`` () =
        let seg = format (makeContextWindowWith 5_000 0 (Some 0))
        (seg.Value |> List.last).Text |> should equal "           0%"
