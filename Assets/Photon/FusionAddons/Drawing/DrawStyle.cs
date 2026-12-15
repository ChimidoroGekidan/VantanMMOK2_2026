namespace Fusion.Addons.Drawing
{
	using UnityEngine;

	public struct DrawStyle
	{
		public static Color DefaultColor     = UnityEngine.Color.white;
		public static float DefaultCullPower = 0.8f;

		public static DrawStyle Default => new DrawStyle(DefaultColor, 0.0f, DefaultCullPower, DefaultColor);

		internal Color _color;
		internal float _duration;
		internal float _cullPower;
		internal Color _fadeColor;

		public DrawStyle(Color color) : this(color, 0.0f, DefaultCullPower, color)
		{
		}

		public DrawStyle(Color color, float duration) : this(color, duration, DefaultCullPower, color)
		{
		}

		public DrawStyle(Color color, float duration, float cullPower) : this(color, duration, cullPower, color)
		{
		}

		public DrawStyle(Color color, float duration, float cullPower, Color fadeColor)
		{
			_color     = color;
			_duration  = duration;
			_cullPower = cullPower;
			_fadeColor = fadeColor;
		}

		public DrawStyle Color(Color color)
		{
			_color = color;
			return this;
		}

		public DrawStyle Duration(float duration)
		{
			_duration = duration;
			return this;
		}

		public DrawStyle Cull(float power = 1.0f)
		{
			_cullPower = power;
			return this;
		}

		public DrawStyle NoCull()
		{
			_cullPower = 0.0f;
			return this;
		}

		public DrawStyle Fade(float duration)
		{
			_duration  = duration;
			_fadeColor = new Color(_color.r, _color.g, _color.b, 0.0f);
			return this;
		}

		public DrawStyle Fade(float duration, Color color)
		{
			_duration  = duration;
			_fadeColor = color;
			return this;
		}

		// Neutrals / Grayscale
		public static DrawStyle White()      => new DrawStyle(new Color(1.0f, 1.0f, 1.0f, 1.0f));
		public static DrawStyle Black()      => new DrawStyle(new Color(0.0f, 0.0f, 0.0f, 1.0f));
		public static DrawStyle Gray()       => new DrawStyle(new Color(0.5f, 0.5f, 0.5f, 1.0f));
		public static DrawStyle LightGray()  => new DrawStyle(new Color(0.75f, 0.75f, 0.75f, 1.0f));
		public static DrawStyle DarkGray()   => new DrawStyle(new Color(0.25f, 0.25f, 0.25f, 1.0f));

		// Primary
		public static DrawStyle Red()        => new DrawStyle(new Color(1.0f, 0.0f, 0.0f, 1.0f));
		public static DrawStyle Green()      => new DrawStyle(new Color(0.0f, 1.0f, 0.0f, 1.0f));
		public static DrawStyle Blue()       => new DrawStyle(new Color(0.0f, 0.0f, 1.0f, 1.0f));

		// Secondary
		public static DrawStyle Yellow()     => new DrawStyle(new Color(1.0f, 1.0f, 0.0f, 1.0f));
		public static DrawStyle Cyan()       => new DrawStyle(new Color(0.0f, 1.0f, 1.0f, 1.0f));
		public static DrawStyle Magenta()    => new DrawStyle(new Color(1.0f, 0.0f, 1.0f, 1.0f));

		// Extended Spectrum
		public static DrawStyle Orange()     => new DrawStyle(new Color(1.0f, 0.65f, 0.0f, 1.0f));
		public static DrawStyle DarkOrange() => new DrawStyle(new Color(1.0f, 0.55f, 0.0f, 1.0f));
		public static DrawStyle Gold()       => new DrawStyle(new Color(1.0f, 0.84f, 0.0f, 1.0f));
		public static DrawStyle Khaki()      => new DrawStyle(new Color(0.94f, 0.90f, 0.55f, 1.0f));

		public static DrawStyle Lime()       => new DrawStyle(new Color(0.2f, 0.8f, 0.2f, 1.0f));
		public static DrawStyle Olive()      => new DrawStyle(new Color(0.5f, 0.5f, 0.0f, 1.0f));
		public static DrawStyle DarkOlive()  => new DrawStyle(new Color(0.33f, 0.42f, 0.18f, 1.0f));

		public static DrawStyle Navy()       => new DrawStyle(new Color(0.0f, 0.0f, 0.5f, 1.0f));
		public static DrawStyle Teal()       => new DrawStyle(new Color(0.0f, 0.5f, 0.5f, 1.0f));
		public static DrawStyle Turquoise()  => new DrawStyle(new Color(0.25f, 0.88f, 0.82f, 1.0f));
		public static DrawStyle Aquamarine() => new DrawStyle(new Color(0.5f, 1.0f, 0.83f, 1.0f));

		public static DrawStyle Violet()     => new DrawStyle(new Color(0.93f, 0.51f, 0.93f, 1.0f));
		public static DrawStyle Indigo()     => new DrawStyle(new Color(0.29f, 0.0f, 0.51f, 1.0f));
		public static DrawStyle Purple()     => new DrawStyle(new Color(0.63f, 0.13f, 0.94f, 1.0f));
		public static DrawStyle Plum()       => new DrawStyle(new Color(0.87f, 0.63f, 0.87f, 1.0f));

		public static DrawStyle Pink()       => new DrawStyle(new Color(1.0f, 0.75f, 0.8f, 1.0f));
		public static DrawStyle HotPink()    => new DrawStyle(new Color(1.0f, 0.41f, 0.71f, 1.0f));
		public static DrawStyle Salmon()     => new DrawStyle(new Color(0.98f, 0.5f, 0.45f, 1.0f));
		public static DrawStyle Coral()      => new DrawStyle(new Color(1.0f, 0.5f, 0.31f, 1.0f));

		public static DrawStyle Brown()      => new DrawStyle(new Color(0.65f, 0.16f, 0.16f, 1.0f));
		public static DrawStyle Sienna()     => new DrawStyle(new Color(0.63f, 0.32f, 0.18f, 1.0f));
		public static DrawStyle Chocolate()  => new DrawStyle(new Color(0.82f, 0.41f, 0.12f, 1.0f));
		public static DrawStyle Tan()        => new DrawStyle(new Color(0.82f, 0.71f, 0.55f, 1.0f));

		// Pastel / Soft
		public static DrawStyle Beige()      => new DrawStyle(new Color(0.96f, 0.96f, 0.86f, 1.0f));
		public static DrawStyle Lavender()   => new DrawStyle(new Color(0.9f, 0.9f, 0.98f, 1.0f));
		public static DrawStyle LightBlue()  => new DrawStyle(new Color(0.68f, 0.85f, 0.9f, 1.0f));
		public static DrawStyle LightGreen() => new DrawStyle(new Color(0.56f, 0.93f, 0.56f, 1.0f));
		public static DrawStyle LightCyan()  => new DrawStyle(new Color(0.88f, 1.0f, 1.0f, 1.0f));
		public static DrawStyle LightPink()  => new DrawStyle(new Color(1.0f, 0.71f, 0.76f, 1.0f));

		public static implicit operator DrawStyle(Color color)    => new DrawStyle(color, 0.0f, DefaultCullPower, color);
		public static implicit operator DrawStyle(float duration) => new DrawStyle(DefaultColor, duration, DefaultCullPower, DefaultColor);
	}
}
