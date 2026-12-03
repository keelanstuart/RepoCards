using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace RepoCards;

sealed class CardConfig
{
	public string Name { get; set; } = "";
	public string Tagline { get; set; } = "";
	public string Icon { get; set; } = "";
	public string? Glyph { get; set; }
	public string GlyphFontFamily { get; set; } = "Segoe UI Symbol, Segoe UI Emoji, Segoe UI, Arial, sans-serif";
	public double GlyphFontSize { get; set; } = 28;
	public string GlyphWeight { get; set; } = "400";
	public string? GlyphColor { get; set; }
	public string[] Screenshots { get; set; } = [];
	public string Background { get; set; } = "#0D1117";
	public string Accent { get; set; } = "#58A6FF";
	public string? Accent2 { get; set; }
	public string Foreground { get; set; } = "#E6EDF3";
	public string? Output { get; set; }
	public double HoldSeconds { get; set; } = 4;
	public double TransitionSeconds { get; set; } = 0.8;
	public string Fit { get; set; } = "contain";
	public string Animation { get; set; } = "slide";
	public double BorderWidth { get; set; } = 2;
	public bool GlyphAsPath { get; set; } = false;
}

static class Program
{
	static readonly XNamespace S = "http://www.w3.org/2000/svg";
	static readonly XNamespace Xlink = "http://www.w3.org/1999/xlink";
	static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
	const int W = 480, H = 340, SX = 16, SY = 82, SW = 448, SH = 202;

	static int Main(string[] args)
	{
		if (args.Length == 0 || args.Contains("--help"))
		{
			Console.WriteLine("RepoCards <card.repocard> [more.repocard ...]\nRepoCards --batch <directory>\nEach configuration produces a self-contained animated SVG.");
			return args.Length == 0 ? 1 : 0;
		}
		try
		{
			string[] files = args[0] == "--batch"
				? args.Length == 2 ? Directory.GetFiles(args[1], "*.card.repocard", SearchOption.AllDirectories).OrderBy(x => x).ToArray() : throw new ArgumentException("Use --batch <directory>.")
				: args;
			if (files.Length == 0) throw new ArgumentException("No card configurations found.");
			int failures = 0;
			foreach (string file in files)
			{
				try { Generate(file); }
				catch (Exception ex) { Console.Error.WriteLine($"{file}: {ex.Message}"); failures++; }
			}
			return failures == 0 ? 0 : 1;
		}
		catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
	}

	static string N(double n) => n.ToString("0.########", CultureInfo.InvariantCulture);
	static XAttribute A(string name, object value) => new(name, value);
	static XElement E(string name, params object[] content) => new(S + name, content);
	static string Color(string value)
	{
		if (!Regex.IsMatch(value, "^#[0-9a-fA-F]{6}$")) throw new ArgumentException($"Invalid color '{value}'. Use #RRGGBB.");
		return value;
	}
	static string ResolvedColor(string? value, string fallback, string accent, string accent2, string fg)
	{
		if (string.IsNullOrWhiteSpace(value))
			return fallback;

		return value.Trim().ToLowerInvariant() switch
		{
			"accent" => accent,
			"accent2" => accent2,
			"foreground" or "fg" => fg,
			"white" => "#FFFFFF",
			_ => Color(value)
		};
	}
	static string Data(string path)
	{
		var mime = Path.GetExtension(path).ToLowerInvariant() switch
		{
			".png" => "image/png",
			".jpg" or ".jpeg" => "image/jpeg",
			".webp" => "image/webp",
			".gif" => "image/gif",
			_ => throw new ArgumentException($"Unsupported image: {path}. Use PNG, JPEG, WebP or GIF (convert ICO to PNG).")
		};
		return $"data:{mime};base64,{Convert.ToBase64String(File.ReadAllBytes(path))}";
	}
	static XElement Image(string path, int x, int y, int w, int h, string fit) => E("image", A("x", x), A("y", y), A("width", w), A("height", h), A("preserveAspectRatio", fit), new XAttribute(Xlink + "href", Data(path)));
	static XElement Rect(int x, int y, int w, int h, int radius, string fill) => E("rect", A("x", x), A("y", y), A("width", w), A("height", h), A("rx", radius), A("fill", fill));
	static XElement Text(string text, int x, int y, int size, string color, string weight = "400") => E("text", A("x", x), A("y", y), A("font-size", size), A("font-weight", weight), A("fill", color), text);
	static XElement GlyphPath(
		string glyph,
		int x, int y, int w, int h,
		string family,
		double size,
		string color,
		string weight)
	{
		using var fontFamily = new FontFamily(family);

		bool bold = weight.Equals(
			"bold", StringComparison.OrdinalIgnoreCase)
			|| (int.TryParse(weight, out int numericWeight)
				&& numericWeight >= 600);

		var style = bold ? FontStyle.Bold : FontStyle.Regular;

		if (!fontFamily.IsStyleAvailable(style))
			style = FontStyle.Regular;

		using var path = new GraphicsPath(FillMode.Winding);

		path.AddString(
			glyph,
			fontFamily,
			(int)style,
			(float)size,
			PointF.Empty,
			StringFormat.GenericTypographic);

		if (path.PointCount == 0)
			throw new ArgumentException(
				$"No outline found for glyph '{glyph}' in '{family}'.");

		// Center the actual glyph geometry inside the badge.
		var bounds = path.GetBounds();

		using var matrix = new Matrix();

		matrix.Translate(
			x + (w - bounds.Width) / 2f - bounds.X,
			y + (h - bounds.Height) / 2f - bounds.Y);

		path.Transform(matrix);

		var points = path.PathPoints;
		var types = path.PathTypes;
		var sb = new StringBuilder();

		string P(PointF p) => $"{N(p.X)} {N(p.Y)}";

		for (int i = 0; i < points.Length;)
		{
			int type = types[i] & 0x07;

			switch (type)
			{
				case 0: // Start
					sb.Append($"M {P(points[i])} ");
					break;

				case 1: // Line
					sb.Append($"L {P(points[i])} ");
					break;

				case 3: // Cubic Bezier
					if (i + 2 >= points.Length)
						throw new InvalidOperationException(
							"Incomplete Bezier segment.");

					sb.Append(
						$"C {P(points[i])} " +
						$"{P(points[i + 1])} " +
						$"{P(points[i + 2])} ");

					i += 2;
					break;

				default:
					throw new InvalidOperationException(
						$"Unsupported path type: {type}");
			}

			// Close the current contour.
			if ((types[i] & 0x80) != 0)
				sb.Append("Z ");

			++i;
		}

		return E("path",
			A("d", sb.ToString().Trim()),
			A("fill", color),
			A("fill-rule", "nonzero"));
	}
	static XElement Glyph(string glyph, int x, int y, int w, int h, string family, double size, string color, string weight)
		=> E("text",
			A("x", N(x + w / 2.0)),
			A("y", N(y + h / 2.0)),
			A("text-anchor", "middle"),
			A("dominant-baseline", "middle"),
			A("font-family", family),
			A("font-size", N(size)),
			A("font-weight", weight),
			A("fill", color),
			glyph);

	static void Generate(string configPath)
	{
		configPath = Path.GetFullPath(configPath);
		string folder = Path.GetDirectoryName(configPath)!;
		string Resolve(string path) => Path.GetFullPath(path, folder);
		var c = JsonSerializer.Deserialize<CardConfig>(File.ReadAllText(configPath), JsonOptions) ?? throw new ArgumentException("Empty configuration.");
		bool useGlyph = !string.IsNullOrWhiteSpace(c.Glyph);
		if (string.IsNullOrWhiteSpace(c.Name) || c.Screenshots is not { Length: > 0 } || (!useGlyph && string.IsNullOrWhiteSpace(c.Icon)))
			throw new ArgumentException("Name, at least one screenshot, and either icon or glyph are required.");
		if (!double.IsFinite(c.HoldSeconds) || !double.IsFinite(c.TransitionSeconds) || c.HoldSeconds < 0.5 || c.TransitionSeconds < 0.1 || c.HoldSeconds > 120 || c.TransitionSeconds > 10)
			throw new ArgumentException("HoldSeconds must be 0.5–120; TransitionSeconds 0.1–10.");
		if (!double.IsFinite(c.GlyphFontSize) || c.GlyphFontSize < 8 || c.GlyphFontSize > 96)
			throw new ArgumentException("GlyphFontSize must be 8–96.");
		string fit = c.Fit.ToLowerInvariant() switch { "contain" => "xMidYMid meet", "cover" => "xMidYMid slice", _ => throw new ArgumentException("Fit must be contain or cover.") };
		string anim = c.Animation.ToLowerInvariant();
		if (anim is not ("slide" or "fade" or "none")) throw new ArgumentException("Animation must be slide, fade or none.");
		string bg = Color(c.Background), accent = Color(c.Accent), accent2 = Color(c.Accent2 ?? c.Accent), fg = Color(c.Foreground);
		string glyphColor = ResolvedColor(c.GlyphColor, fg, accent, accent2, fg);
		var shots = c.Screenshots.Select(Resolve).ToArray();
		if (shots.Length > 12) throw new ArgumentException("Use at most 12 screenshots per card.");
		string output = Resolve(c.Output ?? Path.GetFileNameWithoutExtension(configPath).Replace(".card", "") + ".svg");
		if (Path.GetExtension(output).ToLowerInvariant() != ".svg") throw new ArgumentException("Output must end in .svg.");
		var svg = E("svg", new XAttribute(XNamespace.Xmlns + "xlink", Xlink), A("width", W), A("height", H), A("viewBox", $"0 0 {W} {H}"), A("role", "img"), A("font-family", "Segoe UI, Arial, sans-serif"), E("title", c.Name), E("desc", c.Tagline));
		svg.Add(E("defs", E("linearGradient", A("id", "accent"), A("x1", "0%"), A("y1", "0%"), A("x2", "100%"), A("y2", "100%"), E("stop", A("offset", "0%"), A("stop-color", accent)), E("stop", A("offset", "100%"), A("stop-color", accent2))), E("clipPath", A("id", "screen"), Rect(SX, SY, SW, SH, 10, "white")), E("clipPath", A("id", "nameclip"), Rect(78, 12, 384, 56, 0, "white")), E("clipPath", A("id", "tagclip"), Rect(16, 296, 350, 36, 0, "white"))));
		double inset = c.BorderWidth / 2.0;

		var frame = E("rect",
			A("x", N(inset)),
			A("y", N(inset)),
			A("width", N(W - c.BorderWidth)),
			A("height", N(H - c.BorderWidth)),
			A("rx", 15),
			A("fill", bg),
			A("stroke", "url(#accent)"),
			A("stroke-width", N(c.BorderWidth)));

		svg.Add(frame);
		svg.Add(Rect(16, 16, 52, 52, 10, "#000000"));
		if (useGlyph)
		{
			if (c.GlyphAsPath)
				svg.Add(GlyphPath(
					c.Glyph!, 16, 16, 52, 52,
					c.GlyphFontFamily,
					c.GlyphFontSize,
					glyphColor,
					c.GlyphWeight));
			else
				svg.Add(Glyph(
					c.Glyph!, 16, 16, 52, 52,
					c.GlyphFontFamily,
					c.GlyphFontSize,
					glyphColor,
					c.GlyphWeight));
		}
		else
		{
			svg.Add(Image(
				Resolve(c.Icon),
				20, 20, 44, 44,
				"xMidYMid meet"));
		}
		int nameSize = c.Name.Length > 30 ? 18 : c.Name.Length > 23 ? 22 : 27;
		svg.Add(E("g", A("clip-path", "url(#nameclip)"), Text(c.Name, 80, 47, nameSize, fg, "600")));
		svg.Add(Rect(80, 58, 66, 3, 1, "url(#accent)"));
		svg.Add(Rect(SX, SY, SW, SH, 10, "#090C10"));
		var viewport = E("g", A("clip-path", "url(#screen)"));
		svg.Add(viewport);
		int count = shots.Length;
		double step = c.HoldSeconds + c.TransitionSeconds, duration = count * step;
		bool moving = count > 1 && anim != "none";
		// One copy of each image in defs; a second reference to the first wraps the strip.
		var defs = svg.Element(S + "defs")!;
		for (int i = 0; i < count; i++)
		{
			var img = Image(shots[i], SX, SY, SW, SH, fit); img.Add(A("id", $"shot{i}")); defs.Add(img);
		}
		XElement Use(int i) => E("use", new XAttribute(Xlink + "href", $"#shot{i}"));
		if (!moving) viewport.Add(Use(0));
		else if (anim == "slide")
		{
			var strip = E("g"); viewport.Add(strip);
			for (int i = 0; i <= count; i++) strip.Add(E("g", A("transform", $"translate({i * SW} 0)"), Use(i % count)));
			var times = new List<string> { "0" }; var values = new List<string> { "0 0" };
			for (int i = 0; i < count; i++)
			{
				times.Add(N((i * step + c.HoldSeconds) / duration)); values.Add($"{-i * SW} 0");
				times.Add(N((i + 1) * step / duration)); values.Add($"{-(i + 1) * SW} 0");
			}
			strip.Add(E("animateTransform", A("attributeName", "transform"), A("type", "translate"), A("values", string.Join(";", values)), A("keyTimes", string.Join(";", times)), A("dur", N(duration) + "s"), A("repeatCount", "indefinite"), A("calcMode", "linear")));
		}
		else
		{
			// Each shot fades in over the preceding shot, then fades out for the next.
			for (int i = 0; i < count; i++)
			{
				var layer = E("g", A("opacity", i == 0 ? 1 : 0), Use(i)); viewport.Add(layer);
				var knots = new SortedSet<double> { 0, Math.Round(duration, 8) };
				foreach (double t in new[] { i * step - c.TransitionSeconds, i * step, i * step + c.HoldSeconds, (i + 1) * step })
					knots.Add(Math.Clamp(Math.Round((t % duration + duration) % duration, 8), 0, Math.Round(duration, 8)));
				double Opacity(double t)
				{
					double local = ((t - i * step) % duration + duration) % duration;
					if (local <= c.HoldSeconds) return 1;
					if (local < step) return Math.Clamp((step - local) / c.TransitionSeconds, 0, 1);
					if (local > duration - c.TransitionSeconds) return Math.Clamp((local - duration + c.TransitionSeconds) / c.TransitionSeconds, 0, 1);
					return 0;
				}
				layer.Add(E("animate", A("attributeName", "opacity"), A("values", string.Join(";", knots.Select(t => N(Opacity(t))))), A("keyTimes", string.Join(";", knots.Select(t => N(t / duration)))), A("dur", N(duration) + "s"), A("repeatCount", "indefinite")));
			}
		}
		var outline = Rect(SX, SY, SW, SH, 10, "none"); outline.Add(A("stroke", accent), A("stroke-opacity", "0.55")); svg.Add(outline);
		for (int i = 0; i < count; i++)
		{
			var dot = E("circle", A("cx", W / 2.0 - (count - 1) * 6 + i * 12), A("cy", 291), A("r", 2.8), A("fill", accent), A("opacity", i == 0 ? 1 : 0.3));
			if (moving) dot.Add(E("animate", A("attributeName", "opacity"), A("calcMode", "discrete"), A("values", string.Join(";", Enumerable.Range(0, count + 1).Select(j => j % count == i ? "1" : "0.3"))), A("keyTimes", string.Join(";", Enumerable.Range(0, count + 1).Select(j => N((double)j / count)))), A("dur", N(duration) + "s"), A("repeatCount", "indefinite")));
			svg.Add(dot);
		}
		int taglineSize = c.Tagline.Length > 44 ? 12 : 15;
		svg.Add(E("g", A("clip-path", "url(#tagclip)"), Text(c.Tagline, 16, 319, taglineSize, fg)));
		// The entire card is linked by the README; this is a visual affordance.
		var explore = Text("Explore", 445, 319, 13, accent, "600");
		explore.Add(A("text-anchor", "end"));
		svg.Add(explore);
		svg.Add(E("path", A("d", "M450 319 L460 309 M453 309 H460 V316"),
			A("fill", "none"), A("stroke", accent), A("stroke-width", "1.6"),
			A("stroke-linecap", "round"), A("stroke-linejoin", "round")));

		Directory.CreateDirectory(Path.GetDirectoryName(output)!);
		File.WriteAllText(output, svg.ToString(), new UTF8Encoding(false));
		Console.WriteLine($"{c.Name}: {output} ({new FileInfo(output).Length:N0} bytes)");
		if (new FileInfo(output).Length > 5_000_000) Console.WriteLine("  Tip: resize/compress screenshots to reduce README loading time.");
	}
}
