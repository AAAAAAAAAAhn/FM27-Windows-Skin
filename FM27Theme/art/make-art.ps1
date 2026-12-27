# Draws every image of the skin from scratch (icons and wallpaper). Run it again after changing a shape or colour.
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging;
public static class Art {
  const int S = 128;
  static GraphicsPath Round(float x, float y, float w, float h, float r) { var p = new GraphicsPath(); float d = r * 2; p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90); p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90); p.CloseFigure(); return p; }
  static Color C(string h) { return ColorTranslator.FromHtml(h); }
  static void Tile(string file, string a, string b, Action<Graphics> glyph) {
    using (var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb)) using (var g = Graphics.FromImage(bmp)) {
      g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
      if (a != null) using (var p = Round(6, 6, 116, 116, 30)) {
        using (var br = new LinearGradientBrush(new Rectangle(0, 0, S, S), C(a), C(b), 65f)) g.FillPath(br, p);
        g.SetClip(p); using (var gl = new LinearGradientBrush(new Rectangle(0, 0, S, 64), Color.FromArgb(56, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f)) g.FillEllipse(gl, -30, -52, 188, 110); g.ResetClip();
        using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 2)) g.DrawPath(pen, p);
      }
      glyph(g); bmp.Save(file, ImageFormat.Png);
    }
  }
  static Pen P(float w) { return new Pen(Color.White, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }; }
  static PointF[] Pts(params float[] v) { var r = new PointF[v.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new PointF(v[i * 2], v[i * 2 + 1]); return r; }
  static PointF[] Poly(float cx, float cy, float r, int n, float rot) { var p = new PointF[n]; for (int i = 0; i < n; i++) { double t = rot + i * 2 * Math.PI / n; p[i] = new PointF(cx + (float)(r * Math.Cos(t)), cy + (float)(r * Math.Sin(t))); } return p; }

  public static void Icons(string dir) {
    var w = Brushes.White;
    Tile(dir + "\\app0.png", "#4FA8FF", "#1E5FD8", g => { g.FillPolygon(w, Pts(64, 30, 100, 62, 91, 62, 91, 96, 37, 96, 37, 62, 28, 62)); using (var b = new SolidBrush(C("#2E78E4"))) g.FillRectangle(b, 55, 72, 18, 24); });
    Tile(dir + "\\app1.png", "#35C9A5", "#0E8168", g => { g.FillPolygon(w, Pts(47, 32, 81, 32, 103, 46, 94, 64, 84, 59, 84, 98, 44, 98, 44, 59, 34, 64, 25, 46)); using (var b = new SolidBrush(C("#1FA083"))) g.FillPie(b, 53, 21, 22, 22, 0, 180); });
    Tile(dir + "\\app2.png", "#8BC34A", "#437A1E", g => { using (var p = P(5)) { g.DrawRectangle(p, 32, 28, 64, 72); g.DrawLine(p, 32, 64, 96, 64); g.DrawEllipse(p, 53, 53, 22, 22); g.DrawLines(p, Pts(50, 28, 50, 40, 78, 40, 78, 28)); g.DrawLines(p, Pts(50, 100, 50, 88, 78, 88, 78, 100)); } });
    Tile(dir + "\\app3.png", "#FFB04A", "#D96A12", g => { using (var p = P(8)) { g.DrawEllipse(p, 30, 28, 54, 54); using (var q = P(12)) g.DrawLine(q, 80, 78, 98, 98); } g.FillEllipse(w, 49, 38, 16, 16); g.FillPie(w, 41, 56, 32, 30, 180, 180); });
    Tile(dir + "\\app4.png", "#FF7A6B", "#C9303F", g => { g.FillPolygon(w, Pts(57, 28, 71, 28, 92, 88, 36, 88)); using (var b = new SolidBrush(C("#E0505A"))) { g.FillPolygon(b, Pts(52, 48, 76, 48, 79, 58, 49, 58)); g.FillPolygon(b, Pts(45, 68, 83, 68, 86, 77, 42, 77)); } using (var r = Round(27, 88, 74, 11, 5)) g.FillPath(w, r); });
    Tile(dir + "\\app5.png", "#7C8CFF", "#3C46C4", g => { using (var p = new GraphicsPath()) { p.AddArc(22, 44, 84, 34, 180, 180); p.AddLine(106, 61, 101, 84); p.AddArc(27, 72, 74, 26, 0, 180); p.CloseFigure(); g.FillPath(w, p); } using (var b = new SolidBrush(C("#4A55D2"))) { g.FillEllipse(b, 34, 50, 60, 23); for (int i = 0; i < 5; i++) g.FillRectangle(b, 35 + i * 13, 81 + (i == 0 || i == 4 ? -1 : 2), 6, 9); } using (var b = new SolidBrush(C("#7BE08A"))) g.FillEllipse(b, 43, 55, 42, 14); using (var q = new Pen(Color.White, 2)) g.DrawLine(q, 64, 55, 64, 69); using (var q = P(4)) { g.DrawLine(q, 30, 54, 30, 30); g.DrawLine(q, 98, 54, 98, 30); } g.FillRectangle(w, 22, 24, 17, 10); g.FillRectangle(w, 89, 24, 17, 10); });
    Tile(dir + "\\tile.png", "#3F6FB8", "#17386E", g => { });
    Tile(dir + "\\window.png", "#3F86E8", "#1B4FA8", g => { using (var p = P(5)) { using (var r = Round(30, 36, 68, 56, 8)) g.DrawPath(p, r); g.DrawLine(p, 31, 53, 97, 53); } });
  }

  // Calendar and manager apps, and white glyphs for the home screen.
  public static void Extra(string dir) {
    var w = Brushes.White;
    Tile(dir + "\\cal.png", "#38C6F4", "#0B72C9", g => { using (var r = Round(30, 34, 68, 64, 9)) g.FillPath(w, r); using (var b = new SolidBrush(C("#0B63B8"))) { g.FillRectangle(b, 30, 50, 68, 4); for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++) if (y + x > 0) g.FillRectangle(b, 39 + x * 14, 61 + y * 12, 8, 7); } using (var b = new SolidBrush(C("#FF5A5F"))) g.FillRectangle(b, 67, 73, 8, 7); using (var p = P(7)) { g.DrawLine(p, 47, 27, 47, 39); g.DrawLine(p, 81, 27, 81, 39); } });
    Tile(dir + "\\me.png", "#6FA8FF", "#1745C2", g => { g.FillEllipse(w, 47, 25, 34, 36); using (var p = new GraphicsPath()) { p.AddBezier(28, 102, 28, 76, 44, 68, 54, 67); p.AddLine(54, 67, 74, 67); p.AddBezier(74, 67, 84, 68, 100, 76, 100, 102); p.CloseFigure(); g.FillPath(w, p); } using (var b = new SolidBrush(C("#1B50CE"))) { g.FillPolygon(b, Pts(52, 67, 76, 67, 64, 84)); } g.FillPolygon(w, Pts(61, 68, 67, 68, 70, 92, 64, 99, 58, 92)); });
    Glyph(dir + "\\g_new.png", g => { using (var p = P(10)) { g.DrawLine(p, 64, 32, 64, 96); g.DrawLine(p, 32, 64, 96, 64); } });
    Glyph(dir + "\\g_load.png", g => { using (var p = P(8)) { g.DrawLines(p, Pts(28, 92, 28, 36, 54, 36, 64, 48, 100, 48, 100, 92, 28, 92)); g.DrawLine(p, 28, 62, 100, 62); } });
    Glyph(dir + "\\g_online.png", g => { using (var p = P(7)) { g.DrawEllipse(p, 28, 28, 72, 72); g.DrawEllipse(p, 48, 28, 32, 72); g.DrawLine(p, 30, 64, 98, 64); } });
    Glyph(dir + "\\g_draft.png", g => { using (var p = P(8)) { g.DrawLines(p, Pts(26, 42, 44, 42, 82, 88, 100, 88)); g.DrawLines(p, Pts(26, 88, 44, 88, 82, 42, 100, 42)); g.DrawLines(p, Pts(90, 31, 101, 42, 90, 53)); g.DrawLines(p, Pts(90, 77, 101, 88, 90, 99)); } });
    Glyph(dir + "\\g_nation.png", g => { using (var p = P(8)) { g.DrawLine(p, 38, 28, 38, 102); g.DrawLines(p, Pts(38, 32, 94, 32, 82, 50, 94, 68, 38, 68)); } });
    Glyph(dir + "\\g_find.png", g => { using (var p = P(10)) { g.DrawEllipse(p, 26, 26, 56, 56); g.DrawLine(p, 76, 76, 102, 102); } });
    Glyph(dir + "\\dot.png", g => g.FillEllipse(w, 4, 4, 120, 120));
    Glyph(dir + "\\g_go.png", g => { using (var p = P(11)) g.DrawLines(p, Pts(50, 34, 80, 64, 50, 94)); });
  }
  static void Glyph(string f, Action<Graphics> d) { Tile(f, null, null, d); }

  // Stretched backgrounds for panels, buttons and bars.
  static void Grad(string file, int w, int h, float angle, params string[] stops) {
    using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb)) {
      double rad = angle * Math.PI / 180, dx = Math.Cos(rad), dy = Math.Sin(rad);
      for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
        double t = Math.Max(0, Math.Min(1, ((x + .5) / w * dx + (y + .5) / h * dy) / (Math.Abs(dx) + Math.Abs(dy)))) * (stops.Length - 1); int i = Math.Min((int)t, stops.Length - 2); double f = t - i;
        var a = Hex(stops[i]); var b = Hex(stops[i + 1]); bmp.SetPixel(x, y, Color.FromArgb(M(a.A, b.A, f), M(a.R, b.R, f), M(a.G, b.G, f), M(a.B, b.B, f)));
      }
      bmp.Save(file, ImageFormat.Png);
    }
  }
  static int M(int a, int b, double f) { return (int)Math.Round(a + (b - a) * f); }
  static Color Hex(string s) { return Color.FromArgb(Convert.ToInt32(s.Substring(6, 2), 16), Convert.ToInt32(s.Substring(0, 2), 16), Convert.ToInt32(s.Substring(2, 2), 16), Convert.ToInt32(s.Substring(4, 2), 16)); }
  public static void Surfaces(string dir) {
    Grad(dir + "\\s_panel.png", 8, 256, 90, "1B4383F2", "112C5CF0", "0C2149F0");
    Grad(dir + "\\s_block.png", 8, 256, 90, "12315FE0", "0A1D42E0", "081735E6");
    Grad(dir + "\\s_head.png", 256, 8, 0, "2E8BFF66", "2E8BFF1F", "2E8BFF00");
    Grad(dir + "\\s_btn.png", 128, 32, 25, "14A0FFFF", "0A6BF0FF", "1048D8FF");
    Grad(dir + "\\s_btn2.png", 128, 32, 25, "4BB8FFFF", "2A86FFFF", "2A62F0FF");
    Grad(dir + "\\s_nav.png", 8, 64, 90, "143A78FF", "0C2550FF");
    Grad(dir + "\\s_bar.png", 8, 64, 90, "173F7FF5", "0A1F45FA");
    Grad(dir + "\\s_row.png", 256, 8, 0, "3D94FF55", "3D94FF14");
    Grad(dir + "\\s_glass.png", 8, 256, 90, "0E2A5CD9", "071636E6");
    Grad(dir + "\\t_0.png", 128, 64, 30, "1AA3FFF2", "0A6BF0F2", "0B3FC4F2"); Grad(dir + "\\t_1.png", 64, 64, 45, "0A84FFEE", "0A5BD8EE"); Grad(dir + "\\t_2.png", 64, 64, 45, "00A3E0EE", "0077C2EE");
    Grad(dir + "\\t_3.png", 64, 64, 45, "3568F0EE", "1E3FB8EE"); Grad(dir + "\\t_4.png", 64, 64, 45, "12AFCBEE", "0B7BA8EE"); Grad(dir + "\\t_5.png", 64, 64, 45, "1C4FA8F2", "0B2A66F2");
    Grad(dir + "\\s_grass.png", 32, 128, 80, "0E8A5CFF", "076244FF", "044230FF"); Grad(dir + "\\s_green.png", 128, 32, 25, "2FD08AFF", "12A064FF", "0C7D4EFF"); Grad(dir + "\\s_inst.png", 64, 64, 55, "1F55ABF5", "12377CF5", "0B2454F5");
    Grad(dir + "\\s_hero.png", 256, 8, 0, "1C62D6E6", "123F94CC", "0B296899", "0A225499"); Grad(dir + "\\s_photo.png", 8, 128, 90, "38A6FFFF", "0F4FC4FF", "0B2C74FF"); Grad(dir + "\\s_key.png", 256, 8, 0, "25D07C66", "25D07C22", "25D07C00"); Grad(dir + "\\s_pref.png", 256, 8, 0, "3D94FF66", "3D94FF22", "3D94FF00"); Grad(dir + "\\s_focus.png", 256, 8, 0, "F5A20766", "F5A20722", "F5A20700");
    // Stand-in for a player without a photo: head and shoulders.
    using (var b = new Bitmap(512, 512)) using (var g = Graphics.FromImage(b)) {
      g.SmoothingMode = SmoothingMode.AntiAlias; using (var v = new LinearGradientBrush(new Rectangle(0, 0, 512, 512), Color.FromArgb(255, 168, 200, 246), Color.FromArgb(255, 74, 118, 196), 90f)) using (var p = new GraphicsPath(FillMode.Winding)) {
        p.AddEllipse(168, 78, 176, 214); p.AddRectangle(new Rectangle(214, 250, 84, 96)); p.StartFigure(); p.AddBezier(48, 520, 54, 392, 120, 366, 214, 332); p.AddLine(214, 332, 298, 332); p.AddBezier(298, 332, 392, 366, 458, 392, 464, 520); p.CloseFigure(); g.FillPath(v, p); }
      b.Save(dir + "\\person.png");
    }
    Grass(dir + "\\field.jpg", 600, 760, 8, 14, false); Grass(dir + "\\field2.jpg", 1050, 680, 16, 6, true);
    Grad(dir + "\\s_shirt.png", 8, 128, 90, "2A66C8F5", "0F3576F5", "081E4DFA"); Grad(dir + "\\s_scene.png", 64, 64, 60, "0E5A58FF", "0A3357FF", "071B42FF"); Grad(dir + "\\s_choice.png", 256, 8, 0, "1048D8FF", "0F7BF5FF", "1048D8FF");
    Grad(dir + "\\s_ribbon.png", 8, 64, 90, "12346FF2", "0A2354F2"); Grad(dir + "\\s_row.png", 256, 8, 0, "1A4C9CB8", "0D2A60A6"); Grad(dir + "\\s_board.png", 8, 256, 90, "0E3170F5", "071A42F7");
    Grad(dir + "\\s_card.png", 8, 256, 90, "2B7DF2F2", "1550B8F2", "0B2C6EF2", "081D4CF5"); Grad(dir + "\\s_frost.png", 8, 128, 90, "FFFFFF5C", "BFD9FF38", "8FBCFF45");
    Grad(dir + "\\s_shade.png", 256, 8, 0, "04102BCC", "04102B66", "04102B00", "04102B00");
  }

  static Bitmap Fit(Image src, int w, int h) { var b = new Bitmap(w, h, PixelFormat.Format32bppArgb); using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; using (var ia = new ImageAttributes()) { ia.SetWrapMode(WrapMode.TileFlipXY); g.DrawImage(src, new Rectangle(0, 0, w, h), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia); } } return b; }
  static void Jpg(Bitmap b, string file, long q) { using (var o = new Bitmap(b.Width, b.Height, PixelFormat.Format24bppRgb)) { using (var g = Graphics.FromImage(o)) g.DrawImage(b, 0, 0, b.Width, b.Height); var enc = Array.Find(ImageCodecInfo.GetImageEncoders(), c => c.MimeType == "image/jpeg"); var ep = new EncoderParameters(1); ep.Param[0] = new EncoderParameter(Encoder.Quality, q); o.Save(file, enc, ep); } }
  // The supplied pictures: launcher icon, logo, home picture, and the plain blue behind the game screens.
  public static void Supplied(string src, string dir) {
    using (var i = Image.FromFile(src + "\\icon.png")) using (var b = Fit(i, 192, 192)) b.Save(dir + "\\start.png", ImageFormat.Png);
    System.IO.File.Copy(src + "\\logo.png", dir + "\\logo.png", true);
    using (var i = Image.FromFile(src + "\\home.png")) {
      using (var b = Fit(i, 1920, 1080)) Jpg(b, dir + "\\home.jpg", 92L);
      Plain(dir + "\\wallpaper.jpg");
    }
  }

  // The light theme: the same surfaces around #E3EEF9. Desk.Tex takes l_ files in place of s_ ones when the theme is light.
  public static void Light(string dir) {
    Grad(dir + "\\c_0.png", 8, 128, 90, "2F7FE0FF", "1B4FA8FF");
    Grad(dir + "\\c_1.png", 8, 128, 90, "258A9CFF", "155468FF");
    Grad(dir + "\\c_2.png", 8, 128, 90, "6A5BD6FF", "41359AFF");
    Grad(dir + "\\c_3.png", 8, 128, 90, "9A4FB0FF", "602E78FF");
    Grad(dir + "\\c_4.png", 8, 128, 90, "54709AFF", "33476AFF");

    Grad(dir + "\\l_panel.png", 8, 256, 90, "EBF2F9F7", "E3EDF7F5", "DAE6F3F5");
    Grad(dir + "\\l_block.png", 8, 256, 90, "E8F0F8EE", "E3EDF7EE", "DDE8F4F0");
    Grad(dir + "\\l_head.png", 256, 8, 0, "2E8BFF38", "2E8BFF17", "2E8BFF00");
    Grad(dir + "\\l_nav.png", 8, 64, 90, "DFEAF5FF", "CFDDECFF");
    Grad(dir + "\\l_bar.png", 8, 64, 90, "DCE8F4F7", "C9D9EAFA");
    Grad(dir + "\\l_row.png", 256, 8, 0, "EFF5FBE0", "E6EFF8D0");
    Grad(dir + "\\l_glass.png", 8, 256, 90, "EDF3FAF0", "DCE8F4F0");
    Grad(dir + "\\l_inst.png", 64, 64, 55, "EBF2F9F7", "DDE8F4F7");
    Grad(dir + "\\l_hero.png", 256, 8, 0, "B9D2ECF2", "CADCEFE0", "D8E5F3C0", "D8E5F3C0");
    Grad(dir + "\\l_photo.png", 8, 128, 90, "CFE0F1FF", "B0CBE8FF", "92B5DDFF");
    Grad(dir + "\\l_shirt.png", 8, 128, 90, "EDF3FAF7", "E0EAF5F7", "D0DEEEFA");
    Grad(dir + "\\l_ribbon.png", 8, 64, 90, "E6EFF8F5", "D7E4F1F5");
    Grad(dir + "\\l_board.png", 8, 256, 90, "E9F1F9F7", "D9E5F2F7");
    Grad(dir + "\\l_card.png", 8, 256, 90, "EDF3FAF7", "E3EDF7F7", "D7E4F1F7", "CAD9EAF7");
    Grad(dir + "\\l_shade.png", 256, 8, 0, "E3EEF9CC", "E3EEF966", "E3EEF900", "E3EEF900");
    using (var b = new Bitmap(1920, 1080, PixelFormat.Format32bppArgb)) {
      for (int y = 0; y < 1080; y++) for (int x = 0; x < 1920; x++) {
        double p = Soft(x - 1650, y - 40, 1150), q = Soft(x - 80, y - 1060, 1050), n = (Rough(x, y) - .5) * 1.6;
        b.SetPixel(x, y, Color.FromArgb(255, Cl(198 + 14 * p - 10 * q + n + .5), Cl(214 + 11 * p - 7 * q + n + .5), Cl(231 + 8 * p - 2 * q + n + .5)));
      }
      Jpg(b, dir + "\\l_wallpaper.jpg", 97L);
    }
  }

  // Plain blue with a light from the top right and one from the bottom left. A little noise in the rounding keeps rings and bands away.
  static void Plain(string file) {
    using (var b = new Bitmap(1920, 1080, PixelFormat.Format32bppArgb)) {
      for (int y = 0; y < 1080; y++) for (int x = 0; x < 1920; x++) {
        double t = (x / 1920.0 + y / 1080.0) / 2, p = Soft(x - 1650, y - 40, 1150), q = Soft(x - 80, y - 1060, 1050), n = Rough(x, y) - .5;
        b.SetPixel(x, y, Color.FromArgb(255, Cl(11 - 7 * t + n * 1.6 + 4 * q + .5), Cl(42 - 28 * t + 46 * p + 14 * q + n * 1.6 + .5), Cl(104 - 60 * t + 66 * p + 52 * q + n * 1.6 + .5)));
      }
      Jpg(b, file, 97L);
    }
  }
  static double Soft(double dx, double dy, double r) { double d = Math.Min(1, Math.Sqrt(dx * dx + dy * dy) / r); d = 1 - d; return d * d * (3 - 2 * d); }
  static double Rough(int x, int y) { unchecked { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 255) / 255.0; } }
  // Grass under floodlights: dark edges, bright middle, mown both ways, with a fine grain.
  static void Grass(string file, int w, int h, int across, int along, bool lying) {
    using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb)) {
      for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
        double u = (x + .5) / w, v = (y + .5) / h, dx = (u - .5) * 1.25, dy = (v - .46) * 1.15, d = Math.Min(1, Math.Sqrt(dx * dx + dy * dy) * 1.45), li = 1 - d * d; double m = ((int)(v * along) % 2 == 0 ? 1.0 : 0.0) * (lying ? .25 : 1) + ((int)(u * across) % 2 == 0 ? 1.0 : 0.0) * (lying ? 1 : .35); double k = (.40 + .60 * li) * (.93 + .11 * m) * (.95 + .10 * Rough(x, y));
        b.SetPixel(x, y, Color.FromArgb(255, Cl(20 * k + 14 * li), Cl(128 * k + 12), Cl(88 * k + 20)));
      }
      Jpg(b, file, 93L);
    }
  }
  static int Cl(double v) { return (int)Math.Max(0, Math.Min(255, v)); }

  static void Glow(Graphics g, float x, float y, float r, Color c) { using (var p = new GraphicsPath()) { p.AddEllipse(x - r, y - r, r * 2, r * 2); using (var b = new PathGradientBrush(p)) { b.CenterColor = c; b.SurroundColors = new[] { Color.FromArgb(0, c) }; g.FillPath(b, p); } } }
}
'@
$out = Join-Path $PSScriptRoot 'img'; [void](New-Item -ItemType Directory -Force $out)
[Art]::Icons($out); [Art]::Extra($out); [Art]::Surfaces($out); [Art]::Light($out); [Art]::Supplied("$PSScriptRoot\source", $out)
Get-ChildItem $out | Select-Object Name, Length
