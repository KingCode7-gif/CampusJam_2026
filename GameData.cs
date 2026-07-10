using System.Drawing.Drawing2D;

namespace TypeCastRPG
{
    // Represents the player's gender selection. Used to vary
    // the silhouette rendering (robe shape and hair/hood cue).
    public enum Gender { Male, Female }

    // The four available rune / spell symbols the player can choose.
    // These values map to different shapes drawn by SymbolRenderer.
    public enum SymbolType { Star, Flame, Leaf, Bolt }

    // Stores the player's character choices selected on the setup screen.
    // This static container is read by the UI (GameForm) and other systems
    // that need to know the player's configured name, appearance, and rune.
    public static class GameData
    {
        // Default player name; updated by the setup UI when the player types a name.
        public static string PlayerName = "Hero";

        // The selected gender used to influence avatar rendering.
        public static Gender PlayerGender = Gender.Male;

        // The chosen robe / character color for the player's avatar.
        public static Color CharacterColor = Color.RoyalBlue;

        // Which rune/symbol the player selected (used on the chest emblem and HUD).
        public static SymbolType ChosenSymbol = SymbolType.Star;

        // A small palette of allowed character colors shown on the setup screen.
        // Marked readonly because the choices themselves do not change at runtime.
        public static readonly Color[] ColorChoices =
        {
            Color.RoyalBlue, Color.Crimson, Color.ForestGreen,
            Color.MediumPurple, Color.Goldenrod, Color.Teal
        };

        // Player progression: XP and level. These are simple storage fields
        // used by GameForm to award XP and check for level-ups.
        public static int XP = 0;            // accumulated XP
        public static int Level = 1;         // player progression level

        // XP required to reach the next player level. This function keeps the
        // progression curve simple and tunable from one place.
        public static int XPToNext => 100 + (Level - 1) * 60;
    }

    // Responsible for drawing rune symbols and a simple cloaked character avatar.
    // This renderer is intentionally lightweight: it draws vector shapes into
    // the supplied Graphics context so the same art can be used at different
    // sizes (setup preview, HUD, intro emblem).
    public static class SymbolRenderer
    {
        // Draws a filled symbol of the requested type inside the given bounds
        // using the provided color. The symbol is drawn as vector paths so it
        // scales cleanly to different rectangles.
        public static void DrawSymbol(Graphics g, SymbolType type, RectangleF bounds, Color color)
        {
            using var brush = new SolidBrush(color);
            using var pen = new Pen(color, 3f);
            switch (type)
            {
                case SymbolType.Star:
                    // Star is a 5-pointed polygon built by alternating outer/inner points.
                    g.FillPath(brush, BuildStar(bounds));
                    break;
                case SymbolType.Flame:
                    // Flame uses a closed curve to make a smooth flicker shape.
                    g.FillPath(brush, BuildFlame(bounds));
                    break;
                case SymbolType.Leaf:
                    // Leaf is composed from two arcs to form a teardrop/leaf silhouette.
                    g.FillPath(brush, BuildLeaf(bounds));
                    break;
                case SymbolType.Bolt:
                    // Bolt is a jagged polygon resembling a lightning bolt.
                    g.FillPath(brush, BuildBolt(bounds));
                    break;
            }
        }

        // BuildStar constructs a 5-point star by placing 10 points around a
        // center: alternating outer and inner radii produce the pointed star
        // silhouette. The computation uses basic polar-to-Cartesian math.
        private static GraphicsPath BuildStar(RectangleF b)
        {
            var path = new GraphicsPath();
            // center of the bounding rectangle
            float cx = b.X + b.Width / 2f, cy = b.Y + b.Height / 2f;
            // outer radius reaches the edge of the bounds; inner radius is smaller
            float outerR = b.Width / 2f, innerR = outerR * 0.42f;
            var pts = new PointF[10];
            // produce 10 points (outer, inner, outer, inner, ...)
            for (int i = 0; i < 10; i++)
            {
                // starting angle rotated so one point faces upward
                float ang = (float)(Math.PI / 2 * 3 + i * Math.PI / 5);
                float r = (i % 2 == 0) ? outerR : innerR;
                pts[i] = new PointF(cx + r * (float)Math.Cos(ang), cy + r * (float)Math.Sin(ang));
            }
            path.AddPolygon(pts);
            return path;
        }

        // BuildFlame creates a smooth, curving flame silhouette using
        // AddClosedCurve, which interpolates a smooth curve through the
        // provided control points (relative to the bounding rectangle).
        private static GraphicsPath BuildFlame(RectangleF b)
        {
            var path = new GraphicsPath();
            float x = b.X, y = b.Y, w = b.Width, h = b.Height;
            var pts = new[]
            {
                // top tip, right bulge, inner right, lower right, lower inner,
                // lower left, inner left, left bulge
                new PointF(x + w * 0.5f, y),
                new PointF(x + w * 0.85f, y + h * 0.45f),
                new PointF(x + w * 0.65f, y + h * 0.45f),
                new PointF(x + w * 0.8f, y + h),
                new PointF(x + w * 0.5f, y + h * 0.8f),
                new PointF(x + w * 0.2f, y + h),
                new PointF(x + w * 0.35f, y + h * 0.5f),
                new PointF(x + w * 0.15f, y + h * 0.55f)
            };
            path.AddClosedCurve(pts);
            return path;
        }

        // BuildLeaf draws a symmetric leaf by drawing two opposing arcs
        // (left and right halves) across the bounding rectangle and closing
        // the shape to make a filled leaf silhouette.
        private static GraphicsPath BuildLeaf(RectangleF b)
        {
            var path = new GraphicsPath();
            path.AddArc(b.X, b.Y, b.Width, b.Height, 135, 180);
            path.AddArc(b.X, b.Y, b.Width, b.Height, -45, 180);
            path.CloseFigure();
            return path;
        }

        // BuildBolt constructs a jagged polygon intended to read as a lightning
        // bolt. The points are expressed as fractions of the bounds so the
        // result scales nicely to different sizes.
        private static GraphicsPath BuildBolt(RectangleF b)
        {
            var path = new GraphicsPath();
            float x = b.X, y = b.Y, w = b.Width, h = b.Height;
            var pts = new[]
            {
                new PointF(x + w * 0.55f, y),
                new PointF(x + w * 0.15f, y + h * 0.55f),
                new PointF(x + w * 0.42f, y + h * 0.55f),
                new PointF(x + w * 0.3f, y + h),
                new PointF(x + w * 0.85f, y + h * 0.4f),
                new PointF(x + w * 0.55f, y + h * 0.4f)
            };
            path.AddPolygon(pts);
            return path;
        }

        // DrawCharacter composes a simple cloaked spellcaster silhouette
        // inside the provided area rectangle. It uses the supplied gender and
        // color to vary the robe/hair shape and draws a small rune emblem on
        // the chest to indicate the selected symbol.
        public static void DrawCharacter(Graphics g, Rectangle area, Gender gender, Color color, SymbolType symbol)
        {
            // Use anti-aliasing so curves and rounded shapes look smooth.
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var robeBrush = new SolidBrush(color);
            // Outline pen uses a slightly darker version of the character color.
            using var outline = new Pen(Color.FromArgb(255, ControlDark(color)), 2f);
            using var skinBrush = new SolidBrush(Color.NavajoWhite);

            // center x, head radius and vertical position are all relative to
            // the provided area so the figure scales predictably.
            float cx = area.X + area.Width / 2f;
            float headR = area.Width * 0.14f;
            float headY = area.Y + area.Height * 0.12f;

            // Build the robe/body as a simple trapezoid polygon. The hem width
            // can be wider for female silhouettes to give a different silhouette.
            var robe = new GraphicsPath();
            float bodyTop = headY + headR * 1.6f;
            float bodyBottom = area.Y + area.Height * 0.95f;
            float shoulderW = area.Width * 0.28f;
            float hemW = gender == Gender.Female ? area.Width * 0.42f : area.Width * 0.32f;

            robe.AddPolygon(new[]
            {
                new PointF(cx - shoulderW, bodyTop),
                new PointF(cx + shoulderW, bodyTop),
                new PointF(cx + hemW, bodyBottom),
                new PointF(cx - hemW, bodyBottom)
            });
            g.FillPath(robeBrush, robe);
            g.DrawPath(outline, robe);

            // Head is a simple filled circle with an outline.
            g.FillEllipse(skinBrush, cx - headR, headY, headR * 2, headR * 2);
            g.DrawEllipse(outline, cx - headR, headY, headR * 2, headR * 2);

            // Hair or hood cue: draw different shapes for female vs male to
            // communicate hairstyle / hood length while keeping the design simple.
            using var hairBrush = new SolidBrush(Color.FromArgb(255, 60, 40, 30));
            if (gender == Gender.Female)
            {
                // larger pie/rect shapes approximate long hair peeking below
                // the hood on both sides of the head.
                g.FillPie(hairBrush, cx - headR * 1.05f, headY - headR * 0.1f, headR * 2.1f, headR * 2.1f, 180, 180);
                g.FillRectangle(hairBrush, cx - headR * 1.05f, headY + headR * 0.4f, headR * 0.35f, headR * 1.4f);
                g.FillRectangle(hairBrush, cx + headR * 0.7f, headY + headR * 0.4f, headR * 0.35f, headR * 1.4f);
            }
            else
            {
                // shorter cap-like hair/hood for male silhouette.
                g.FillPie(hairBrush, cx - headR * 1.02f, headY - headR * 0.15f, headR * 2.04f, headR * 1.6f, 180, 180);
            }

            // Draw a small white rune emblem on the chest to indicate the
            // player's chosen symbol; its size and position are relative to the area.
            float symSize = area.Width * 0.16f;
            var symBounds = new RectangleF(cx - symSize / 2f, bodyTop + area.Height * 0.08f, symSize, symSize);
            DrawSymbol(g, symbol, symBounds, Color.White);
        }

        // Returns a darker variant of the provided color by subtracting a fixed
        // amount from each RGB channel while clamping at zero. Used for outlines.
        private static Color ControlDark(Color c) =>
            Color.FromArgb(Math.Max(c.R - 60, 0), Math.Max(c.G - 60, 0), Math.Max(c.B - 60, 0));
    }
}
