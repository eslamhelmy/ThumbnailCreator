# Thumbnail Creator Prompt

Use this prompt to generate a new YouTube thumbnail with the same style and layout.

---

## Prompt

Generate a new YouTube thumbnail by modifying `Program.cs` in this project. Follow these exact steps and keep all existing structure — only change the **configurable values** listed below.

### What to change

1. **Title lines** (3 lines of bold text, left-aligned):
   - Line 1 (white): e.g. `"MICROSOFT"`
   - Line 2 (yellow `#FFD93D`): e.g. `"RELEASE"`
   - Line 3 (white): e.g. `"FLOW"`

2. **Category badge** (top-left white badge): e.g. `"DEVOPS"`

3. **Subtitle** (below title box, white, smaller font): e.g. `"Branching Strategy for Large Teams"`

4. **Output filename**: e.g. `"thumbnail-microsoft-release-flow.png"`

### What to keep exactly the same

- **Canvas**: 1280x720 px
- **Background**: Vibrant orange `#E8611A` with diagonal stripe pattern (`#D4550F`, 3px, 60px spacing)
- **Title box**: Semi-transparent dark overlay at `(40, 120, 750, 380)`
- **Badge**: White bg at `(60, 140, 160, 45)`, Montserrat Bold 28px, dark navy text
- **Title font**: Montserrat Black 90px, lines at y=205, y=305, y=405
- **Subtitle**: Montserrat Bold 28px at `(60, 540)`
- **Branding**: `"ArabDevSimplified"` at `(60, 585)`, semi-transparent white
- **Person image**: Load `person.png` from project root, flood-fill remove white background from edges, scale to 75% of canvas height, position bottom-right with `personWidth * 0.27` offset
- **Fonts**: `/Library/Fonts/Montserrat-Black.ttf` and `/Library/Fonts/Montserrat-Bold.ttf`

### Tech stack

- .NET 10 console app (top-level statements)
- `SixLabors.ImageSharp` + `SixLabors.ImageSharp.Drawing`
- Run with: `dotnet run --no-launch-profile`

### Example

To create a thumbnail about "Docker Compose":
- Badge: `"CONTAINERS"`
- Line 1: `"DOCKER"`
- Line 2: `"COMPOSE"`
- Line 3: `"TIPS"`
- Subtitle: `"Simplify Your Multi-Container Setup"`
- Output: `"thumbnail-docker-compose-tips.png"`
