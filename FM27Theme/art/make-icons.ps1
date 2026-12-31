# Draws the icons of the bookmark apps from scratch, in the manner of make-art.ps1. Run it again after changing a shape or colour.
param([string]$Out = "$PSScriptRoot\img")
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging;
public static class Icons {
  const int S = 128; static readonly Brush w = Brushes.White;
  static Color C(string h) { return ColorTranslator.FromHtml(h); }
  static SolidBrush B(string h) { return new SolidBrush(C(h)); }
  static GraphicsPath Round(float x, float y, float a, float h, float r) { var p = new GraphicsPath(); float d = r * 2; p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + a - d, y, d, d, 270, 90); p.AddArc(x + a - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90); p.CloseFigure(); return p; }
  static Pen P(float t, string c = "#FFFFFF") { return new Pen(C(c), t) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }; }
  static PointF[] Pts(params float[] v) { var r = new PointF[v.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new PointF(v[i * 2], v[i * 2 + 1]); return r; }
  static PointF[] Star(float cx, float cy, float r, float q, int n) { var p = new PointF[n * 2]; for (int i = 0; i < p.Length; i++) { double t = -Math.PI / 2 + i * Math.PI / n; float k = i % 2 == 0 ? r : q; p[i] = new PointF(cx + (float)(k * Math.Cos(t)), cy + (float)(k * Math.Sin(t))); } return p; }
  static void Box(Graphics g, Brush b, float x, float y, float a, float h, float r) { using (var p = Round(x, y, a, h, r)) g.FillPath(b, p); }
  static void Person(Graphics g, Brush b, float cx, float top, float k) { g.FillEllipse(b, cx - 11 * k, top, 22 * k, 23 * k); using (var p = new GraphicsPath()) { p.AddArc(cx - 21 * k, top + 27 * k, 42 * k, 44 * k, 180, 180); p.CloseFigure(); g.FillPath(b, p); } }
  static void Ball(Graphics g, float cx, float cy, float r, string dark) { g.FillEllipse(w, cx - r, cy - r, r * 2, r * 2); var st = g.Save(); using (var p = new GraphicsPath()) { p.AddEllipse(cx - r, cy - r, r * 2, r * 2); g.SetClip(p); } using (var b = B(dark)) using (var pen = P(r * 0.12f, dark)) { var v = new PointF[5]; for (int i = 0; i < 5; i++) { double t = -Math.PI / 2 + i * 2 * Math.PI / 5; v[i] = new PointF(cx + (float)(r * 0.40 * Math.Cos(t)), cy + (float)(r * 0.40 * Math.Sin(t))); float ox = cx + (float)(r * 1.02 * Math.Cos(t)), oy = cy + (float)(r * 1.02 * Math.Sin(t)); g.DrawLine(pen, v[i], new PointF(ox, oy)); g.FillEllipse(b, ox - r * 0.30f, oy - r * 0.30f, r * 0.60f, r * 0.60f); } g.FillPolygon(b, v); } g.Restore(st); }
  static void Tile(string file, string a, string b, Action<Graphics> glyph) {
    using (var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb)) using (var g = Graphics.FromImage(bmp)) {
      g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
      using (var p = Round(6, 6, 116, 116, 30)) {
        using (var br = new LinearGradientBrush(new Rectangle(0, 0, S, S), C(a), C(b), 65f)) g.FillPath(br, p);
        g.SetClip(p); using (var gl = new LinearGradientBrush(new Rectangle(0, 0, S, 64), Color.FromArgb(56, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f)) g.FillEllipse(gl, -30, -52, 188, 110); g.ResetClip();
        using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 2)) g.DrawPath(pen, p);
      }
      glyph(g); bmp.Save(file, ImageFormat.Png);
    }
  }
  public static void Make(string d) {
    d += "\\b_";
    Tile(d + "news.png", "#5C7CFA", "#2B3FAE", g => { Box(g, w, 27, 32, 74, 64, 8); using (var b = B("#3A50C4")) { g.FillRectangle(b, 36, 42, 56, 9); g.FillRectangle(b, 36, 60, 24, 26); for (int i = 0; i < 4; i++) g.FillRectangle(b, 67, 60 + i * 7.3f, i == 3 ? 16 : 25, 4); } });
    Tile(d + "msg.png", "#4CD07D", "#148A4C", g => { Box(g, w, 25, 37, 78, 55, 9); using (var p = P(6, "#1E9C58")) { g.DrawLines(p, Pts(31, 45, 64, 70, 97, 45)); } });
    Tile(d + "first.png", "#2EB6D8", "#0C6A94", g => { g.FillPolygon(w, Pts(47, 30, 81, 30, 104, 45, 95, 64, 85, 59, 85, 99, 43, 99, 43, 59, 33, 64, 24, 45)); using (var b = B("#1689B2")) { g.FillPie(b, 53, 19, 22, 22, 0, 180); g.FillPolygon(b, Pts(55, 60, 65, 52, 71, 52, 71, 88, 62, 88, 62, 64, 55, 68)); } });
    Tile(d + "setpiece.png", "#6CCB5F", "#23792E", g => { using (var p = P(6)) { g.DrawLine(p, 40, 28, 40, 100); g.DrawArc(p, 4, 66, 72, 72, -88, 80); } g.FillPolygon(w, Pts(43, 28, 80, 42, 43, 57)); Ball(g, 86, 83, 16, "#2B8236"); });
    Tile(d + "staff.png", "#FFC145", "#D9810B", g => { using (var p = P(6)) g.DrawArc(p, 32, 20, 30, 30, 90, 200); g.FillEllipse(w, 30, 47, 50, 50); g.FillPolygon(w, Pts(55, 47, 104, 47, 104, 65, 78, 70)); using (var b = B("#DE8C18")) { g.FillEllipse(b, 45, 62, 20, 20); g.FillRectangle(b, 78, 47, 7, 11); } });
    Tile(d + "youth.png", "#FF8FB1", "#CC3B71", g => { using (var p = new GraphicsPath()) { p.AddLines(Pts(42, 60, 42, 82)); p.AddBezier(42, 82, 52, 95, 76, 95, 86, 82); p.AddLine(86, 82, 86, 60); p.CloseFigure(); g.FillPath(w, p); } using (var o = P(5, "#DD5587")) g.DrawPolygon(o, Pts(64, 33, 106, 53, 64, 73, 22, 53)); g.FillPolygon(w, Pts(64, 33, 106, 53, 64, 73, 22, 53)); using (var p = P(5)) g.DrawLine(p, 98, 56, 98, 80); g.FillEllipse(w, 93, 78, 10, 12); });
    Tile(d + "fixtures.png", "#36C2B4", "#0C7A78", g => { Action<float, Brush> sh = (x, b) => { using (var p = new GraphicsPath()) { p.AddLines(Pts(x, 36, x + 32, 36, x + 32, 60)); p.AddBezier(x + 32, 60, x + 32, 76, x + 22, 84, x + 16, 88); p.AddBezier(x + 16, 88, x + 10, 84, x, 76, x, 60); p.CloseFigure(); g.FillPath(b, p); } }; sh(25, w); sh(71, w); using (var b = B("#1B9C94")) { g.FillRectangle(b, 38, 36, 6, 48); g.FillRectangle(b, 71, 52, 32, 8); } using (var p = P(4)) { g.DrawLine(p, 64, 54, 64, 54.1f); g.DrawLine(p, 64, 68, 64, 68.1f); } });
    Tile(d + "hierarchy.png", "#A77BF3", "#5B2FB8", g => { g.FillPolygon(w, Pts(64, 25, 77, 48, 51, 48)); g.FillPolygon(w, Pts(48, 54, 80, 54, 92, 74, 36, 74)); g.FillPolygon(w, Pts(33, 80, 95, 80, 107, 100, 21, 100)); });
    Tile(d + "groups.png", "#FF9E5E", "#CB4E1C", g => { using (var b = new SolidBrush(Color.FromArgb(205, 255, 255, 255))) { Person(g, b, 38, 41, 0.86f); Person(g, b, 90, 41, 0.86f); } var st = g.Save(); using (var b = B("#DF6B34")) { g.TranslateTransform(0, -4); Person(g, b, 64, 37, 1.28f); } g.Restore(st); Person(g, w, 64, 38, 1.08f); });
    Tile(d + "medical.png", "#FF6F7D", "#C21F3E", g => { Box(g, w, 28, 28, 72, 72, 16); using (var b = B("#E03A55")) { Box(g, b, 56, 39, 16, 50, 4); Box(g, b, 39, 56, 50, 16, 4); } });
    Tile(d + "players.png", "#4E8DF5", "#1C48AE", g => { using (var p = new GraphicsPath()) { p.AddArc(27, 28, 54, 20, 180, 180); p.AddLine(81, 38, 81, 86); p.AddArc(27, 76, 54, 20, 0, 180); p.CloseFigure(); g.FillPath(w, p); } using (var p = P(4, "#2F62CC")) { g.DrawArc(p, 27, 28, 54, 20, 0, 180); g.DrawArc(p, 27, 46, 54, 20, 0, 180); g.DrawArc(p, 27, 63, 54, 20, 0, 180); } using (var b = B("#2A5AC2")) g.FillEllipse(b, 58, 57, 46, 46); Person(g, w, 81, 64, 0.72f); });
    Tile(d + "transfers.png", "#22C1A0", "#0A6E70", g => { g.FillPolygon(w, Pts(28, 43, 74, 43, 74, 31, 102, 50, 74, 69, 74, 57, 28, 57)); using (var b = new SolidBrush(Color.FromArgb(215, 255, 255, 255))) g.FillPolygon(b, Pts(100, 73, 54, 73, 54, 61, 26, 80, 54, 99, 54, 87, 100, 87)); });
    Tile(d + "shortlist.png", "#F7B733", "#C9720A", g => { Box(g, w, 32, 27, 58, 74, 9); using (var b = B("#D98A1B")) { for (int i = 0; i < 3; i++) { g.FillEllipse(b, 41, 41 + i * 17, 8, 8); g.FillRectangle(b, 54, 42.5f + i * 17, i == 2 ? 10 : 26, 5); } g.FillPolygon(b, Star(83, 83, 26, 12, 5)); } g.FillPolygon(w, Star(83, 83, 19, 8.5f, 5)); });
    Tile(d + "budget.png", "#8BC96A", "#3E7F2F", g => { using (var p = P(6)) g.DrawLines(p, Pts(36, 42, 78, 29, 84, 42)); Box(g, w, 26, 42, 76, 56, 10); using (var b = B("#529A3F")) Box(g, b, 72, 60, 32, 20, 10); g.FillEllipse(w, 78, 65, 10, 10); });
    Tile(d + "staffsearch.png", "#F58F6C", "#B9432A", g => { using (var p = P(8)) g.DrawEllipse(p, 29, 27, 58, 58); using (var q = P(12)) g.DrawLine(q, 83, 81, 99, 99); g.FillPolygon(w, Pts(52, 39, 64, 39, 61.5f, 49, 67, 65, 58, 75, 49, 65, 54.5f, 49)); });
    Tile(d + "stafftransfers.png", "#5BB7E8", "#1B6296", g => { Person(g, w, 48, 32, 1.02f); g.FillPolygon(w, Pts(28, 79, 28, 79.2f, 68, 79.2f, 68, 79)); using (var p = P(6)) { g.DrawLine(p, 76, 46, 100, 46); g.DrawLines(p, Pts(92, 37, 101, 46, 92, 55)); g.DrawLine(p, 101, 74, 77, 74); g.DrawLines(p, Pts(85, 65, 76, 74, 85, 83)); } Box(g, w, 28, 88, 40, 7, 3.5f); });
    Tile(d + "finances.png", "#3FC583", "#0E7046", g => { Action<float, float> coin = (x, y) => { using (var o = P(5, "#239761")) { using (var p = Round(x, y, 40, 13, 6.5f)) { g.DrawPath(o, p); g.FillPath(w, p); } } }; for (int i = 0; i < 3; i++) coin(24, 86 - i * 15); for (int i = 0; i < 5; i++) coin(64, 86 - i * 15); });
    Tile(d + "competitions.png", "#FFCF4A", "#C98A08", g => { using (var p = P(6)) { g.DrawArc(p, 27, 36, 26, 28, 90, 180); g.DrawArc(p, 75, 36, 26, 28, 270, 180); } using (var p = new GraphicsPath()) { p.AddLine(42, 28, 86, 28); p.AddBezier(86, 28, 86, 62, 78, 72, 64, 74); p.AddBezier(64, 74, 50, 72, 42, 62, 42, 28); p.CloseFigure(); g.FillPath(w, p); } g.FillRectangle(w, 60, 72, 8, 16); Box(g, w, 44, 87, 40, 12, 4); using (var b = B("#DDA01E")) g.FillPolygon(b, Star(64, 48, 12, 5.2f, 5)); });
    Tile(d + "data.png", "#9A7BFF", "#4430B4", g => { for (int i = 0; i < 4; i++) { float h = new float[] { 18, 30, 24, 42 }[i]; Box(g, w, 29 + i * 19, 100 - h, 13, h, 3); } using (var p = P(5)) g.DrawLines(p, Pts(35, 65, 54, 49, 73, 56, 92, 33)); foreach (var q in Pts(35, 65, 54, 49, 73, 56, 92, 33)) g.FillEllipse(w, q.X - 6, q.Y - 6, 12, 12); });
    Tile(d + "season.png", "#FF7A9A", "#A81E5B", g => { Box(g, w, 28, 26, 72, 76, 10); using (var b = B("#CF3F74")) { g.FillPolygon(b, Star(64, 50, 16, 7f, 5)); float[] h = { 12, 20, 15 }; for (int i = 0; i < 3; i++) Box(g, b, 43 + i * 16, 93 - h[i], 10, h[i], 2); } });
    Tile(d + "vision.png", "#5E9BEB", "#2C4F9E", g => { g.FillPolygon(w, Pts(22, 98, 60, 50, 74, 68, 82, 59, 108, 98)); using (var p = P(5)) g.DrawLine(p, 60, 50, 60, 26); g.FillPolygon(w, Pts(62, 24, 86, 32, 62, 41)); using (var b = B("#4478C8")) g.FillPolygon(b, Pts(60, 60, 70, 73, 63, 71, 58, 77, 51, 72)); });
  }
}
"@
[Icons]::Make($Out)