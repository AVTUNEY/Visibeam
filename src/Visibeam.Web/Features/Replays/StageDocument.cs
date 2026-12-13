namespace Visibeam.Web.Features.Replays;

internal static class StageDocument
{
    private const string Head =
        """
        <!doctype html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <title>Recording</title>
        <style>
        html, body { margin: 0; height: 100%; background: transparent; }
        body { position: relative; overflow-x: hidden; }
        #stage { position: absolute; top: 0; left: 0; transform-origin: 0 0; background: #fff; }
        .replayer-wrapper { position: relative; }
        .replayer-wrapper iframe { border: 0; }
        .replayer-mouse { position: absolute; z-index: 1; width: 20px; height: 20px; margin: -10px 0 0 -10px; border-radius: 50%; background: rgb(0 113 227 / 55%); box-shadow: 0 0 0 2px #fff; transition: left 50ms linear, top 50ms linear; }
        .replayer-mouse.active { animation: press 240ms ease-out 1; }
        .replayer-mouse-tail { position: absolute; pointer-events: none; }
        .layer { position: absolute; inset: 0; pointer-events: none; }
        .layer canvas { display: block; width: 100%; height: 100%; }
        .band { position: absolute; left: 0; right: 0; box-sizing: border-box; border-top: 1px dashed rgb(0 64 128 / 60%); background: rgb(0 113 227 / calc(var(--share) * 45%)); }
        .band span { position: absolute; top: 8px; right: 8px; padding: 4px 12px; border-radius: 980px; background: #1d1d1f; color: #fff; font: 500 20px/1.3 system-ui, sans-serif; }
        @keyframes press { 50% { transform: scale(2); } }
        @media (prefers-reduced-motion: reduce) { .replayer-mouse { transition: none; animation: none; } }
        </style>
        </head>
        <body>
        <div id="stage"></div>
        """;

    public static string Of(string nonce) =>
        $"""{Head}<script type="module" nonce="{nonce}" src="/_content/Visibeam.Components/js/stage.js"></script></body></html>""";
}
