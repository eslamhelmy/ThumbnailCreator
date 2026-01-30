using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

const int width = 1280;
const int height = 720;

// Load fonts
var fontCollection = new FontCollection();
var montserratBlack = fontCollection.Add("/Library/Fonts/Montserrat-Black.ttf");
var montserratBold = fontCollection.Add("/Library/Fonts/Montserrat-Bold.ttf");

// Load and prepare person image once (reuse across variants)
var projectRoot = Directory.GetParent(AppContext.BaseDirectory)!.Parent!.Parent!.Parent!.Parent!.FullName;
var personPath = System.IO.Path.Combine(projectRoot, "person.png");
using var personImageOriginal = Image.Load<Rgba32>(personPath);

// Flood-fill background removal
var w = personImageOriginal.Width;
var h = personImageOriginal.Height;
var visited = new bool[w, h];
var queue = new Queue<(int x, int y)>();

personImageOriginal.ProcessPixelRows(accessor =>
{
    for (int y = 0; y < h; y++)
    {
        var row = accessor.GetRowSpan(y);
        if (y == 0 || y == h - 1)
        {
            for (int x = 0; x < w; x++)
            {
                var p = row[x];
                if (p.R > 210 && p.G > 210 && p.B > 210)
                {
                    queue.Enqueue((x, y));
                    visited[x, y] = true;
                }
            }
        }
        else
        {
            if (row[0].R > 210 && row[0].G > 210 && row[0].B > 210)
            {
                queue.Enqueue((0, y));
                visited[0, y] = true;
            }
            var pr = row[w - 1];
            if (pr.R > 210 && pr.G > 210 && pr.B > 210)
            {
                queue.Enqueue((w - 1, y));
                visited[w - 1, y] = true;
            }
        }
    }
});

int[] dx = { -1, 1, 0, 0 };
int[] dy = { 0, 0, -1, 1 };
var bgPixels = new HashSet<(int, int)>();
var pixelBuffer = new Rgba32[w * h];
personImageOriginal.CopyPixelDataTo(pixelBuffer);

while (queue.Count > 0)
{
    var (cx, cy) = queue.Dequeue();
    bgPixels.Add((cx, cy));
    for (int d = 0; d < 4; d++)
    {
        int nx = cx + dx[d];
        int ny = cy + dy[d];
        if (nx >= 0 && nx < w && ny >= 0 && ny < h && !visited[nx, ny])
        {
            visited[nx, ny] = true;
            var np = pixelBuffer[ny * w + nx];
            if (np.R > 200 && np.G > 200 && np.B > 200)
                queue.Enqueue((nx, ny));
        }
    }
}

personImageOriginal.ProcessPixelRows(accessor =>
{
    for (int y = 0; y < accessor.Height; y++)
    {
        var row = accessor.GetRowSpan(y);
        for (int x = 0; x < row.Length; x++)
        {
            if (bgPixels.Contains((x, y)))
            {
                row[x].A = 0;
            }
            else
            {
                int bgNeighbors = 0;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + dx[d];
                    int ny = y + dy[d];
                    if (nx >= 0 && nx < w && ny >= 0 && ny < h && bgPixels.Contains((nx, ny)))
                        bgNeighbors++;
                }
                if (bgNeighbors > 0)
                    row[x].A = (byte)(255 - bgNeighbors * 40);
            }
        }
    }
});

// Load Claude icon (black on transparent) for compositing
var claudeIconPath = System.IO.Path.Combine(projectRoot, "claude-icon-black.png");
using var claudeIconOriginal = Image.Load<Rgba32>(claudeIconPath);

// Helper: create a tinted copy of the Claude icon at a given size and color
Image<Rgba32> CreateTintedClaudeIcon(int size, Rgba32 tintColor)
{
    var icon = claudeIconOriginal.Clone();
    icon.Mutate(c => c.Resize(size, size));
    icon.ProcessPixelRows(accessor =>
    {
        for (int y = 0; y < accessor.Height; y++)
        {
            var row = accessor.GetRowSpan(y);
            for (int x = 0; x < row.Length; x++)
            {
                var p = row[x];
                // The icon is black on white bg from qlmanage — black pixels are the icon
                // Invert: dark pixels become our tinted color, white/light pixels become transparent
                if (p.R < 128 && p.G < 128 && p.B < 128)
                {
                    // Icon pixel — apply tint color with original darkness as alpha factor
                    byte darkness = (byte)(255 - p.R);
                    byte a = (byte)(tintColor.A * darkness / 255);
                    row[x] = new Rgba32(tintColor.R, tintColor.G, tintColor.B, a);
                }
                else
                {
                    // Background pixel — make transparent
                    row[x] = new Rgba32(0, 0, 0, 0);
                }
            }
        }
    });
    return icon;
}

// Scale person image
var personHeight = (int)(height * 0.75);
var scaleFactor = (float)personHeight / personImageOriginal.Height;
var personWidth = (int)(personImageOriginal.Width * scaleFactor);
personImageOriginal.Mutate(ctx => ctx.Resize(personWidth, personHeight));
var personX = width - personWidth + (int)(personWidth * 0.27);
var personY = height - personHeight;

// ─── Helper: Draw badge, subtitle, branding ───
void DrawSharedText(IImageProcessingContext ctx, Font badgeFont, Font subtitleFont, FontFamily montBold,
    string badgeLabel, Color badgeBgColor, Color badgeTextColor,
    float badgeX, float badgeY, float badgeW,
    string subtitle, Color subtitleColor, float subtitleX, float subtitleY,
    string brand, Color brandColor, float brandX, float brandY)
{
    // Badge
    var badgeOpts = new RichTextOptions(badgeFont)
    {
        Origin = new PointF(badgeX + badgeW / 2, badgeY + 10),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Top
    };
    ctx.Fill(badgeBgColor, new RectangularPolygon(badgeX, badgeY, badgeW, 45));
    ctx.DrawText(badgeOpts, badgeLabel, badgeTextColor);

    // Subtitle
    ctx.DrawText(new RichTextOptions(subtitleFont)
    {
        Origin = new PointF(subtitleX, subtitleY),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top
    }, subtitle, subtitleColor);

    // Branding
    ctx.DrawText(new RichTextOptions(montBold.CreateFont(22))
    {
        Origin = new PointF(brandX, brandY),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top
    }, brand, brandColor);
}

// ─── Helper: draw a filled circle ───
void FillCircle(IImageProcessingContext ctx, float cx, float cy, float r, Color color)
{
    var circle = new EllipsePolygon(cx, cy, r);
    ctx.Fill(color, circle);
}

// ─── Helper: draw Claude sparkle icon (4-pointed star) ───
void DrawSparkle(IImageProcessingContext ctx, float cx, float cy, float size, Color color)
{
    // Vertical spike
    ctx.DrawLine(Pens.Solid(color, 2), new PointF(cx, cy - size), new PointF(cx, cy + size));
    // Horizontal spike
    ctx.DrawLine(Pens.Solid(color, 2), new PointF(cx - size, cy), new PointF(cx + size, cy));
    // Diagonal spikes (shorter)
    float d = size * 0.55f;
    ctx.DrawLine(Pens.Solid(color, 1.5f), new PointF(cx - d, cy - d), new PointF(cx + d, cy + d));
    ctx.DrawLine(Pens.Solid(color, 1.5f), new PointF(cx + d, cy - d), new PointF(cx - d, cy + d));
    // Center dot
    FillCircle(ctx, cx, cy, 2.5f, color);
}

// ─── Helper: draw a terminal prompt icon ───
void DrawTerminalIcon(IImageProcessingContext ctx, float x, float y, float size, Color borderColor, Color promptColor)
{
    // Terminal box
    ctx.Draw(Pens.Solid(borderColor, 2), new RectangularPolygon(x, y, size, size * 0.7f));
    // Top bar
    ctx.Fill(borderColor, new RectangularPolygon(x, y, size, size * 0.18f));
    // Prompt ">"
    float py = y + size * 0.45f;
    ctx.DrawLine(Pens.Solid(promptColor, 2), new PointF(x + size * 0.15f, py - 4), new PointF(x + size * 0.3f, py + 2));
    ctx.DrawLine(Pens.Solid(promptColor, 2), new PointF(x + size * 0.15f, py + 8), new PointF(x + size * 0.3f, py + 2));
    // Cursor line
    ctx.DrawLine(Pens.Solid(promptColor, 2), new PointF(x + size * 0.4f, py - 2), new PointF(x + size * 0.65f, py - 2));
}

// ═══════════════════════════════════════════════════════════════
// VARIANT 1 — Terminal with Slash Commands List (purple accent)
// ═══════════════════════════════════════════════════════════════
{
    using var image = new Image<Rgba32>(width, height);
    var bgColor = Color.Parse("#0B1D29");
    var accentPurple = Color.Parse("#A855F7");
    var termBg = Color.Parse("#0D1117");
    var greenText = Color.Parse("#3FB950");
    var blueText = Color.Parse("#58A6FF");
    var grayText = Color.Parse("#8B949E");
    var whiteText = Color.Parse("#E6EDF3");

    var titleFont = montserratBlack.CreateFont(80);
    var subtitleFont = montserratBold.CreateFont(26);
    var badgeFont = montserratBold.CreateFont(26);
    var termFont = montserratBold.CreateFont(15);

    image.Mutate(ctx =>
    {
        ctx.Fill(bgColor);

        // Faint vertical grid lines
        var gridPen = Pens.Solid(new Color(new Rgba32(255, 255, 255, 15)), 1);
        for (int gx = 80; gx < width; gx += 80)
            ctx.DrawLine(gridPen, new PointF(gx, 0), new PointF(gx, height));

        // Badge "CLAUDE CODE"
        DrawSharedText(ctx, badgeFont, subtitleFont, montserratBold,
            "CLAUDE CODE", new Color(new Rgba32(168, 85, 247, 230)), Color.Parse("#0F1923"),
            50, 50, 210,
            "Automate Repetitive Tasks in Seconds", new Color(new Rgba32(255, 255, 255, 180)), 50, 290,
            "ArabDevSimplified", new Color(new Rgba32(255, 255, 255, 140)), 50, 680);

        // Title line 1: "SLASH" (white)
        ctx.DrawText(new RichTextOptions(titleFont)
        {
            Origin = new PointF(50, 110),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        }, "SLASH", Color.White);

        // Title line 2: "COMMANDS" (accent purple)
        ctx.DrawText(new RichTextOptions(titleFont)
        {
            Origin = new PointF(50, 190),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        }, "COMMANDS", accentPurple);

        // ── Terminal window with slash commands (y:350-620, x:50-700) ──
        float termX = 50, termY = 350, termW = 650, termH = 270;

        // Terminal border
        ctx.Fill(new Color(new Rgba32(48, 54, 61, 200)), new RectangularPolygon(termX, termY, termW, termH));

        // Title bar
        ctx.Fill(Color.Parse("#1C2128"), new RectangularPolygon(termX, termY, termW, 32));

        // Three dots
        FillCircle(ctx, termX + 18, termY + 16, 6, Color.Parse("#FF5F57"));
        FillCircle(ctx, termX + 38, termY + 16, 6, Color.Parse("#FEBC2E"));
        FillCircle(ctx, termX + 58, termY + 16, 6, Color.Parse("#28C840"));

        // Title bar text
        ctx.DrawText(new RichTextOptions(montserratBold.CreateFont(13))
        {
            Origin = new PointF(termX + termW / 2, termY + 16),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        }, "claude — custom slash commands", grayText);

        // Terminal body
        ctx.Fill(termBg, new RectangularPolygon(termX, termY + 32, termW, termH - 32));

        // Slash command entries
        float lineH = 26;
        float startY2 = termY + 46;
        float textX = termX + 16;

        // Line 1
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX, startY2) }, ">", greenText);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX + 18, startY2) }, "/review-pr", accentPurple);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX + 140, startY2) }, "-- review current PR changes", grayText);

        // Line 2
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX, startY2 + lineH) }, ">", greenText);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX + 18, startY2 + lineH) }, "/commit", accentPurple);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX + 108, startY2 + lineH) }, "-- smart commit with message", grayText);

        // Line 3
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX, startY2 + lineH * 2) }, ">", greenText);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX + 18, startY2 + lineH * 2) }, "/fix-lint", accentPurple);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX + 126, startY2 + lineH * 2) }, "-- auto-fix lint errors", grayText);

        // Line 4
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX, startY2 + lineH * 3) }, ">", greenText);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX + 18, startY2 + lineH * 3) }, "/gen-tests", accentPurple);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX + 140, startY2 + lineH * 3) }, "-- generate unit tests", grayText);

        // Blank line then active command
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX, startY2 + lineH * 5) }, "$", greenText);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX + 18, startY2 + lineH * 5) }, "claude", blueText);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX + 80, startY2 + lineH * 5) }, "/review-pr 42", whiteText);

        // Output
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX, startY2 + lineH * 6) }, "Reviewing PR #42... 15 files changed", grayText);
        ctx.DrawText(new RichTextOptions(termFont) { Origin = new PointF(textX, startY2 + lineH * 7) }, "Analysis complete. 3 suggestions found.", greenText);

        // Cursor
        ctx.Fill(new Color(new Rgba32(230, 237, 243, 180)), new RectangularPolygon(textX, startY2 + lineH * 8 + 4, 9, 18));
    });

    // Claude icon near title (large) and smaller decorative ones
    using var claudeV1Big = CreateTintedClaudeIcon(70, new Rgba32(168, 85, 247, 180));
    image.Mutate(ctx => ctx.DrawImage(claudeV1Big, new Point(530, 100), 1f));
    using var claudeV1Small = CreateTintedClaudeIcon(35, new Rgba32(168, 85, 247, 100));
    image.Mutate(ctx => ctx.DrawImage(claudeV1Small, new Point(620, 215), 1f));

    // Overlay person
    using var personClone = personImageOriginal.Clone();
    image.Mutate(ctx => ctx.DrawImage(personClone, new Point(personX, personY), 1f));

    // Bottom accent bar
    image.Mutate(ctx => ctx.Fill(accentPurple, new RectangularPolygon(0, height - 6, width, 6)));

    var outputPath = System.IO.Path.Combine(projectRoot, "thumbnail-claude-code-slash-commands-v1-terminal.png");
    await image.SaveAsPngAsync(outputPath);
    Console.WriteLine($"Saved: {outputPath}");
}

// ═══════════════════════════════════════════════════════════════
// VARIANT 2 — Command Blocks / Cards (orange accent)
// ═══════════════════════════════════════════════════════════════
{
    using var image = new Image<Rgba32>(width, height);
    var bgColor = Color.Parse("#0F0A1A");
    var accentOrange = Color.Parse("#F78166");
    var greenText = Color.Parse("#3FB950");
    var blueText = Color.Parse("#58A6FF");
    var grayText = Color.Parse("#8B949E");

    var titleFont = montserratBlack.CreateFont(80);
    var subtitleFont = montserratBold.CreateFont(26);
    var badgeFont = montserratBold.CreateFont(26);
    var cmdFont = montserratBold.CreateFont(20);
    var descFont = montserratBold.CreateFont(14);

    image.Mutate(ctx =>
    {
        ctx.Fill(bgColor);

        // Faint vertical grid lines
        var gridPen = Pens.Solid(new Color(new Rgba32(255, 255, 255, 15)), 1);
        for (int gx = 80; gx < width; gx += 80)
            ctx.DrawLine(gridPen, new PointF(gx, 0), new PointF(gx, height));

        // Badge "CLAUDE CODE"
        DrawSharedText(ctx, badgeFont, subtitleFont, montserratBold,
            "CLAUDE CODE", new Color(new Rgba32(247, 129, 102, 230)), Color.Parse("#0F0A1A"),
            50, 50, 210,
            "Build Your Own AI Workflow Shortcuts", new Color(new Rgba32(255, 255, 255, 180)), 50, 290,
            "ArabDevSimplified", new Color(new Rgba32(255, 255, 255, 140)), 50, 680);

        // Title line 1: "SLASH" (white)
        ctx.DrawText(new RichTextOptions(titleFont)
        {
            Origin = new PointF(50, 110),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        }, "SLASH", Color.White);

        // Title line 2: "COMMANDS" (accent orange)
        ctx.DrawText(new RichTextOptions(titleFont)
        {
            Origin = new PointF(50, 190),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        }, "COMMANDS", accentOrange);

        // ── Command cards (y:350-620, x:50-750) ──
        string[] cmds = { "/review-pr", "/commit", "/gen-tests" };
        string[] descs = { "Review Changes", "Smart Commit", "Generate Tests" };
        string[] icons = { "< >", ">>", "{ }" };
        Color[] cmdColors = { blueText, greenText, accentOrange };

        float cardW = 195;
        float cardH = 110;
        float cardGap = 25;
        float startX = 55;
        float cardY = 370;

        for (int i = 0; i < cmds.Length; i++)
        {
            float cx2 = startX + i * (cardW + cardGap);

            // Card background
            ctx.Fill(new Color(new Rgba32(255, 255, 255, 20)), new RectangularPolygon(cx2, cardY, cardW, cardH));

            // Top accent line on card
            ctx.Fill(cmdColors[i], new RectangularPolygon(cx2, cardY, cardW, 3));

            // Icon
            ctx.DrawText(new RichTextOptions(montserratBold.CreateFont(24))
            {
                Origin = new PointF(cx2 + cardW / 2, cardY + 28),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }, icons[i], cmdColors[i]);

            // Command name
            ctx.DrawText(new RichTextOptions(cmdFont)
            {
                Origin = new PointF(cx2 + cardW / 2, cardY + 58),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }, cmds[i], Color.White);

            // Description
            ctx.DrawText(new RichTextOptions(descFont)
            {
                Origin = new PointF(cx2 + cardW / 2, cardY + 85),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }, descs[i], grayText);

            // Arrow between cards
            if (i < cmds.Length - 1)
            {
                float arrowX1 = cx2 + cardW + 4;
                float arrowX2 = cx2 + cardW + cardGap - 4;
                float arrowMidY = cardY + cardH / 2;
                ctx.DrawLine(Pens.Solid(new Color(new Rgba32(247, 129, 102, 100)), 3),
                    new PointF(arrowX1, arrowMidY), new PointF(arrowX2, arrowMidY));
                ctx.DrawLine(Pens.Solid(new Color(new Rgba32(247, 129, 102, 100)), 3),
                    new PointF(arrowX2 - 8, arrowMidY - 6), new PointF(arrowX2, arrowMidY));
                ctx.DrawLine(Pens.Solid(new Color(new Rgba32(247, 129, 102, 100)), 3),
                    new PointF(arrowX2 - 8, arrowMidY + 6), new PointF(arrowX2, arrowMidY));
            }
        }

        // "Saved hours" banner below cards
        float savedY = cardY + cardH + 25;
        ctx.Fill(new Color(new Rgba32(247, 129, 102, 30)), new RectangularPolygon(startX, savedY, 3 * cardW + 2 * cardGap, 40));
        ctx.DrawText(new RichTextOptions(montserratBold.CreateFont(20))
        {
            Origin = new PointF(startX + (3 * cardW + 2 * cardGap) / 2, savedY + 20),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        }, "SAVED ME HOURS OF REPETITIVE WORK", accentOrange);

    });

    // Claude icon near title
    using var claudeV2Big = CreateTintedClaudeIcon(70, new Rgba32(247, 129, 102, 180));
    image.Mutate(ctx => ctx.DrawImage(claudeV2Big, new Point(530, 100), 1f));
    using var claudeV2Small = CreateTintedClaudeIcon(35, new Rgba32(247, 129, 102, 100));
    image.Mutate(ctx => ctx.DrawImage(claudeV2Small, new Point(620, 215), 1f));

    // Overlay person
    using var personClone2 = personImageOriginal.Clone();
    image.Mutate(ctx => ctx.DrawImage(personClone2, new Point(personX, personY), 1f));

    // Bottom accent bar
    image.Mutate(ctx => ctx.Fill(accentOrange, new RectangularPolygon(0, height - 6, width, 6)));

    var outputPath = System.IO.Path.Combine(projectRoot, "thumbnail-claude-code-slash-commands-v2-blocks.png");
    await image.SaveAsPngAsync(outputPath);
    Console.WriteLine($"Saved: {outputPath}");
}

// ═══════════════════════════════════════════════════════════════
// VARIANT 3 — Radial Slash Symbol with Commands (teal accent)
// ═══════════════════════════════════════════════════════════════
{
    using var image = new Image<Rgba32>(width, height);
    var bgColor = Color.Parse("#0D0B1A");
    var accentTeal = Color.Parse("#00D4AA");
    var dimTeal = new Color(new Rgba32(0, 212, 170, 60));
    var greenText = Color.Parse("#3FB950");
    var blueText = Color.Parse("#58A6FF");
    var grayText = Color.Parse("#8B949E");

    var titleFont = montserratBlack.CreateFont(80);
    var subtitleFont = montserratBold.CreateFont(26);
    var badgeFont = montserratBold.CreateFont(26);
    var slashFont = montserratBlack.CreateFont(160);
    var cmdSmallFont = montserratBold.CreateFont(16);

    image.Mutate(ctx =>
    {
        ctx.Fill(bgColor);

        // Faint vertical grid lines
        var gridPen = Pens.Solid(new Color(new Rgba32(255, 255, 255, 15)), 1);
        for (int gx = 80; gx < width; gx += 80)
            ctx.DrawLine(gridPen, new PointF(gx, 0), new PointF(gx, height));

        // Badge "CLAUDE CODE"
        DrawSharedText(ctx, badgeFont, subtitleFont, montserratBold,
            "CLAUDE CODE", new Color(new Rgba32(0, 212, 170, 230)), Color.Parse("#0D0B1A"),
            50, 50, 210,
            "How They Saved My Dev Time", new Color(new Rgba32(255, 255, 255, 180)), 50, 290,
            "ArabDevSimplified", new Color(new Rgba32(255, 255, 255, 140)), 50, 680);

        // Title line 1: "SLASH" (white)
        ctx.DrawText(new RichTextOptions(titleFont)
        {
            Origin = new PointF(50, 110),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        }, "SLASH", Color.White);

        // Title line 2: "COMMANDS" (accent teal)
        ctx.DrawText(new RichTextOptions(titleFont)
        {
            Origin = new PointF(50, 190),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        }, "COMMANDS", accentTeal);

        // ── Large "/" with radiating commands (y:350-620, x:50-750) ──

        // Glow circles behind the slash
        FillCircle(ctx, 350, 480, 100, new Color(new Rgba32(0, 212, 170, 20)));
        FillCircle(ctx, 350, 480, 70, new Color(new Rgba32(0, 212, 170, 30)));
        FillCircle(ctx, 350, 480, 45, new Color(new Rgba32(0, 212, 170, 15)));

        // Big "/" symbol
        ctx.DrawText(new RichTextOptions(slashFont)
        {
            Origin = new PointF(310, 395),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        }, "/", accentTeal);

        // Radiating command names
        // Top-right
        ctx.DrawLine(Pens.Solid(dimTeal, 2), new PointF(390, 430), new PointF(480, 380));
        ctx.DrawText(new RichTextOptions(cmdSmallFont)
        {
            Origin = new PointF(490, 375),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        }, "/review-pr", blueText);

        // Right
        ctx.DrawLine(Pens.Solid(dimTeal, 2), new PointF(400, 480), new PointF(490, 460));
        ctx.DrawText(new RichTextOptions(cmdSmallFont)
        {
            Origin = new PointF(500, 455),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        }, "/commit", greenText);

        // Bottom-right
        ctx.DrawLine(Pens.Solid(dimTeal, 2), new PointF(380, 540), new PointF(480, 560));
        ctx.DrawText(new RichTextOptions(cmdSmallFont)
        {
            Origin = new PointF(490, 555),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        }, "/gen-tests", accentTeal);

        // Bottom-left
        ctx.DrawLine(Pens.Solid(dimTeal, 2), new PointF(310, 550), new PointF(220, 580));
        ctx.DrawText(new RichTextOptions(cmdSmallFont)
        {
            Origin = new PointF(100, 575),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        }, "/fix-lint", Color.Parse("#D29922"));

        // Top-left
        ctx.DrawLine(Pens.Solid(dimTeal, 2), new PointF(310, 430), new PointF(210, 400));
        ctx.DrawText(new RichTextOptions(cmdSmallFont)
        {
            Origin = new PointF(80, 395),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        }, "/deploy", Color.Parse("#F78166"));

        // Left
        ctx.DrawLine(Pens.Solid(dimTeal, 2), new PointF(300, 490), new PointF(200, 490));
        ctx.DrawText(new RichTextOptions(cmdSmallFont)
        {
            Origin = new PointF(80, 485),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        }, "/refactor", blueText);

    });

    // Claude icon near title and near the slash graphic
    using var claudeV3Big = CreateTintedClaudeIcon(70, new Rgba32(0, 212, 170, 180));
    image.Mutate(ctx => ctx.DrawImage(claudeV3Big, new Point(530, 100), 1f));
    using var claudeV3Small = CreateTintedClaudeIcon(40, new Rgba32(0, 212, 170, 100));
    image.Mutate(ctx => ctx.DrawImage(claudeV3Small, new Point(260, 600), 1f));
    // "CLAUDE CODE" text label next to the small icon
    image.Mutate(ctx => ctx.DrawText(new RichTextOptions(montserratBold.CreateFont(16))
    {
        Origin = new PointF(310, 620),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Center
    }, "CLAUDE CODE", accentTeal));

    // Overlay person
    using var personClone3 = personImageOriginal.Clone();
    image.Mutate(ctx => ctx.DrawImage(personClone3, new Point(personX, personY), 1f));

    // Bottom accent bar
    image.Mutate(ctx => ctx.Fill(accentTeal, new RectangularPolygon(0, height - 6, width, 6)));

    var outputPath = System.IO.Path.Combine(projectRoot, "thumbnail-claude-code-slash-commands-v3-radial.png");
    await image.SaveAsPngAsync(outputPath);
    Console.WriteLine($"Saved: {outputPath}");
}

Console.WriteLine("Done! All 3 slash commands variants generated.");