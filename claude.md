# Thumbnail Creator — Project Guide

## Overview

.NET 10 console app that programmatically generates YouTube thumbnails (1280x720) using SixLabors.ImageSharp + ImageSharp.Drawing. No external image downloads — all graphics are drawn in code.

## Tech Stack

- .NET 10.0 top-level statements console app
- `SixLabors.ImageSharp` 3.1.12
- `SixLabors.ImageSharp.Drawing` 2.1.7
- Run with: `dotnet run --no-launch-profile`

## Project Structure

- `ThumbnailsCreator/Program.cs` — all drawing logic (single file)
- `ThumbnailsCreator/ThumbnailsCreator.csproj` — project file
- `person.png` — person photo in project root, composited into every thumbnail
- `ReadyToPublish/` — folder for final chosen thumbnails
- Output PNGs go to project root

## Fonts

- **Montserrat Black**: `/Library/Fonts/Montserrat-Black.ttf` — used for titles
- **Montserrat Bold**: `/Library/Fonts/Montserrat-Bold.ttf` — used for badges, subtitles, labels, branding

---

## Chosen Style to Mimic (ReadyToPublish reference)

The approved thumbnail style is based on `thumbnail-microsoft-release-flow-v1-git-branch.png`. **Every new thumbnail should follow this exact layout and structure**, only changing the topic-specific content.

### Layout

- **Title**: top-left, compact 2 lines (Montserrat Black 80px)
  - Line 1 at `(50, 110)` — white
  - Line 2 at `(50, 190)` — first word in **accent color**, second word in white (e.g. "RELEASE" green + "FLOW" white)
- **Badge**: top-left at `(50, 50)` — 160x45 colored rectangle with dark text (Montserrat Bold 26px)
- **Subtitle**: at `(50, 290)` — one descriptive line (Montserrat Bold 26px, white at 180 alpha)
- **Branding**: `"ArabDevSimplified"` at **bottom-left** `(50, 680)` (Montserrat Bold 22px, white at 140 alpha)
- **Topic graphic**: center-left area (y:350–620, x:50–750) — a programmatic illustration relevant to the topic
- **Person image**: bottom-right, 75% canvas height, `personWidth * 0.27` inward offset
- **Bottom accent bar**: 6px tall, full width, accent color — **drawn after person** so it's never covered

### Colors

- **Background**: dark tone (e.g. `#0B1D29` dark teal-navy)
- **Background texture**: faint vertical grid lines (white at 15 alpha, 1px, every 80px)
- **Accent color**: used on one title word + badge background + bottom bar (e.g. green `#3FB950`)
- **Badge text**: dark color matching background
- White text for title, subtitle, branding (various alpha levels)

### Topic Graphic Guidelines

- Draw programmatically with `DrawLine`, `Fill` (rectangles), `EllipsePolygon` (circles), `DrawText`
- Use 2–3 colors related to the topic (not just the accent color)
- Include labeled elements (small text labels, Montserrat Bold 18px)
- Graphic should visually represent the topic (e.g. git branches for branching, architecture boxes for system design, flow arrows for workflows)
- Keep within x:50–750, y:350–620 to avoid overlapping the person

### Draw Order (important)

1. Background fill + texture
2. Badge, title, subtitle, branding text
3. Topic graphic
4. Person image overlay
5. Bottom accent bar (last, so it renders on top of person)

---

## How to Create a New Thumbnail

Modify `Program.cs`. Change only these values:

1. **Badge label** — e.g. `"DEVOPS"`, `"CONTAINERS"`, `"ARCHITECTURE"`
2. **Title line 1** — topic name word 1 (white), e.g. `"DOCKER"`
3. **Title line 2** — word in accent color + word in white, e.g. `"COMPOSE"` (accent) + `"TIPS"` (white)
4. **Subtitle** — one descriptive line, e.g. `"Simplify Your Multi-Container Setup"`
5. **Accent color** — one hex color for accent word, badge bg, bottom bar
6. **Background color** — one dark hex color
7. **Topic graphic** — new drawing code for the center-left area
8. **Output filename** — descriptive PNG name

### Example: Creating a "Docker Compose" thumbnail

- Badge: `"CONTAINERS"`
- Line 1: `"DOCKER"` (white)
- Line 2: `"COMPOSE"` (accent) + `"TIPS"` (white)
- Subtitle: `"Simplify Your Multi-Container Setup"`
- Accent: `#2496ED` (Docker blue)
- Background: `#0B1A2B`
- Graphic: stacked container boxes with arrows between them, labeled "web", "api", "db"
- Output: `"thumbnail-docker-compose-tips.png"`

---

## Color Palette Reference

| Purpose | Hex | Notes |
|---------|-----|-------|
| Dark teal-navy bg | `#0B1D29` | Approved style background |
| Green accent | `#3FB950` | Branch/success, approved accent |
| Blue accent | `#58A6FF` | Links/main branch |
| Amber accent | `#D29922` | Feature/warning |
| Teal accent | `#00D4AA` | CI/CD highlights |
| Orange accent | `#F78166` | Terminal highlights |
| Gray text | `#8B949E` | Muted/secondary |
| White text | `#E6EDF3` | Primary text on dark |

## Design Principles

- All graphics **drawn programmatically** — no external images except `person.png`
- Keep text readable: large bold titles, high contrast against dark backgrounds
- Topic graphic should be visually recognizable and relevant to the subject
- Bottom accent bar always drawn **after** person overlay
- Generate **3 variants** with different background colors, accent colors, and topic graphics — then pick the best one for `ReadyToPublish/`
