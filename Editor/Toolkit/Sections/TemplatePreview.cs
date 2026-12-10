using Elora.SDK.Editor.Configuration;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Sections
{
    public class TemplatePreview : VisualElement
    {
        private const float Scale = 0.5f;
        private const int Density = 2;
        private const int FillGradientWidth = 64;
        private const int BottomOffset = 24;
        private const int ProgressGap = 16;
        private const int StripePeriod = 20;
        private const float StripeAlpha = 0.22f;
        private const float MinimumRingSize = 16f;
        private const float MaximumRingShare = 0.6f;

        private readonly VisualElement _logo = new VisualElement();
        private readonly VisualElement _progress = new VisualElement();
        private readonly VisualElement _track = new VisualElement();
        private readonly VisualElement _fill = new VisualElement();
        private readonly VisualElement _stripes = new VisualElement();
        private readonly VisualElement _ring = new VisualElement();
        private readonly Label _text = new Label();
        private EloraSDKEditorSettings _settings;
        private Texture2D _backgroundTexture;
        private Texture2D _fillTexture;
        private Texture2D _stripesTexture;
        private Texture2D _ringTexture;
        private float _progressValue;
        private float _ringThickness;

        public TemplatePreview()
        {
            AddToClassList("elora-template-preview");
            style.alignSelf = Align.Center;
            SetScaleMode(_logo, ScaleMode.ScaleToFit);
            Add(_logo);

            _progress.style.alignItems = Align.Center;
            _progress.style.alignSelf = Align.Stretch;
            _progress.style.left = 0;
            _progress.style.right = 0;
            _track.style.overflow = Overflow.Hidden;
            _fill.style.height = Length.Percent(100);
            _fill.style.overflow = Overflow.Hidden;
            _stripes.style.position = Position.Absolute;
            _stripes.style.left = 0;
            _stripes.style.top = 0;
            SetScaleMode(_stripes, ScaleMode.StretchToFill);
            _fill.Add(_stripes);
            _track.Add(_fill);
            SetScaleMode(_ring, ScaleMode.StretchToFill);
            _progress.Add(_track);
            _progress.Add(_ring);
            Add(_progress);

            _text.AddToClassList("elora-text");
            _text.style.marginTop = 10;
            Add(_text);
        }

        public float Progress
        {
            get => _progressValue;
            set
            {
                _progressValue = Mathf.Clamp01(value);

                if (_settings != null)
                {
                    ShowProgressValue();
                }
            }
        }

        public void Show(EloraSDKEditorSettings settings, Texture2D logo, int width, int height)
        {
            _settings = settings;
            style.width = width;
            style.height = height;
            ShowBackground(settings.LoaderBackground, width, height);
            ShowLogo(logo, width);
            ShowProgress(width, height);
            _text.text = settings.LoadingText;
            _text.style.color = settings.TextColor;
            _text.style.display = string.IsNullOrEmpty(settings.LoadingText) ? DisplayStyle.None : DisplayStyle.Flex;
            ShowProgressValue();
        }

        private void ShowBackground(TemplateBackground background, int width, int height)
        {
            style.backgroundColor = background.Color;
            style.backgroundImage = StyleKeyword.None;

            if (background.Kind == BackgroundKind.Image)
            {
                if (background.Image != null)
                {
                    style.backgroundImage = background.Image;
                    SetScaleMode(this, ScaleMode.ScaleAndCrop);
                }

                return;
            }

            if (background.Kind == BackgroundKind.Color)
            {
                return;
            }

            _backgroundTexture = Ensure(_backgroundTexture, width, height);
            Apply(_backgroundTexture, GradientPixels(background, _backgroundTexture));
            style.backgroundImage = _backgroundTexture;
            SetScaleMode(this, ScaleMode.StretchToFill);
            MarkDirtyRepaint();
        }

        private Color[] GradientPixels(TemplateBackground background, Texture2D texture)
        {
            int width = texture.width;
            int height = texture.height;
            float radians = background.Angle * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
            float halfLength = Mathf.Max(0.0001f, (Mathf.Abs(width * direction.x) + Mathf.Abs(height * direction.y)) * 0.5f);
            float radius = Mathf.Max(0.0001f, Mathf.Sqrt(width * width + height * height) * 0.5f);
            Color[] pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 point = new Vector2(x + 0.5f - width * 0.5f, y + 0.5f - height * 0.5f);
                    float position = background.Radial ? point.magnitude / radius : (Vector2.Dot(point, direction) / halfLength + 1f) * 0.5f;
                    pixels[y * width + x] = Color.Lerp(background.GradientFrom, background.GradientTo, Mathf.Clamp01(position));
                }
            }

            return pixels;
        }

        private void ShowLogo(Texture2D logo, int width)
        {
            float logoWidth = Mathf.Min(_settings.LogoSize * Scale, width * 0.6f);
            _logo.style.display = _settings.LogoMode == LogoMode.None ? DisplayStyle.None : DisplayStyle.Flex;
            _logo.style.width = logoWidth;
            _logo.style.height = logo == null ? logoWidth * 0.5f : logoWidth * logo.height / Mathf.Max(1f, logo.width);
            _logo.style.backgroundImage = logo;
            _logo.EnableInClassList("elora-template-preview__logo-placeholder", logo == null);
        }

        private void ShowProgress(int width, int height)
        {
            ProgressStyle kind = _settings.ProgressStyle;
            bool ring = kind == ProgressStyle.Ring;
            bool bottom = _settings.ProgressAtBottom;
            _progress.style.position = bottom ? Position.Absolute : Position.Relative;
            _progress.style.bottom = bottom ? new StyleLength((float)BottomOffset) : new StyleLength(StyleKeyword.Auto);
            _progress.style.marginTop = bottom ? 0 : ProgressGap;
            _track.style.display = ring ? DisplayStyle.None : DisplayStyle.Flex;
            _ring.style.display = ring ? DisplayStyle.Flex : DisplayStyle.None;
            float barHeight = Mathf.Max(1, _settings.ProgressHeight);

            if (ring)
            {
                float size = Mathf.Clamp(_settings.ProgressRingSize * Scale, MinimumRingSize, Mathf.Min(width, height) * MaximumRingShare);
                _ringThickness = Mathf.Clamp(_settings.ProgressHeight * Scale, 1.5f, size * 0.5f);
                _ring.style.width = size;
                _ring.style.height = size;
                _ringTexture = Ensure(_ringTexture, Mathf.CeilToInt(size * Density), Mathf.CeilToInt(size * Density));
                _ring.style.backgroundImage = _ringTexture;
                return;
            }

            int inset = _settings.ProgressPadding + _settings.ProgressBorderWidth;
            float fillHeight = Mathf.Max(0f, barHeight - inset * 2f);
            _track.style.width = Length.Percent(_settings.ProgressWidthPercent);
            _track.style.height = barHeight;
            _track.style.backgroundColor = _settings.ProgressTrack;
            SetBorder(_track, _settings.ProgressBorderWidth, _settings.ProgressBorderColor);
            SetPadding(_track, _settings.ProgressPadding);
            SetRadius(_track, Mathf.Min(_settings.ProgressRadius, barHeight * 0.5f));
            _fill.style.backgroundColor = _settings.ProgressFill;
            _fill.style.backgroundImage = _settings.ProgressGradient ? FillGradient() : null;
            SetScaleMode(_fill, ScaleMode.StretchToFill);
            SetRadius(_fill, Mathf.Min(Mathf.Max(0f, _settings.ProgressRadius - inset), fillHeight * 0.5f));
            _stripes.style.display = kind == ProgressStyle.Striped && fillHeight >= 1f ? DisplayStyle.Flex : DisplayStyle.None;

            if (kind == ProgressStyle.Striped && fillHeight >= 1f)
            {
                float stripesWidth = Mathf.Max(1f, width * _settings.ProgressWidthPercent / 100f - inset * 2f);
                _stripes.style.width = stripesWidth;
                _stripes.style.height = fillHeight;
                _stripes.style.backgroundImage = Stripes(Mathf.CeilToInt(stripesWidth * Density), Mathf.CeilToInt(fillHeight * Density));
            }
        }

        private void ShowProgressValue()
        {
            _fill.style.width = Length.Percent(Mathf.RoundToInt(_progressValue * 100f));

            if (_settings.ProgressStyle == ProgressStyle.Ring && _ringTexture != null)
            {
                Apply(_ringTexture, RingPixels(_ringTexture.width, _progressValue));
                _ring.MarkDirtyRepaint();
            }
        }

        private Color FillColor(float position)
        {
            return _settings.ProgressGradient ? Color.Lerp(_settings.ProgressFill, _settings.ProgressFillTo, position) : _settings.ProgressFill;
        }

        private Color[] RingPixels(int size, float amount)
        {
            float outer = size * 0.5f;
            float inner = outer - _ringThickness * Density;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float offsetX = x + 0.5f - outer;
                    float offsetY = y + 0.5f - outer;
                    float distance = Mathf.Sqrt(offsetX * offsetX + offsetY * offsetY);
                    float coverage = Mathf.Clamp01(outer - distance) * Mathf.Clamp01(distance - inner);

                    if (coverage <= 0f)
                    {
                        continue;
                    }

                    float turn = Mathf.Repeat(Mathf.Atan2(offsetX, offsetY) / (Mathf.PI * 2f), 1f);
                    Color color = turn < amount ? FillColor(turn / amount) : _settings.ProgressTrack;
                    color.a *= coverage;
                    pixels[y * size + x] = color;
                }
            }

            return pixels;
        }

        private Texture2D FillGradient()
        {
            _fillTexture = Ensure(_fillTexture, FillGradientWidth, 1);
            Color[] pixels = new Color[FillGradientWidth];

            for (int x = 0; x < FillGradientWidth; x++)
            {
                pixels[x] = Color.Lerp(_settings.ProgressFill, _settings.ProgressFillTo, x / (float)(FillGradientWidth - 1));
            }

            Apply(_fillTexture, pixels);
            return _fillTexture;
        }

        private Texture2D Stripes(int width, int height)
        {
            _stripesTexture = Ensure(_stripesTexture, width, height);
            Color[] pixels = new Color[width * height];
            Color stripe = new Color(1f, 1f, 1f, StripeAlpha);
            float period = StripePeriod * Density;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (Mathf.Repeat(x + y, period) < period * 0.5f)
                    {
                        pixels[y * width + x] = stripe;
                    }
                }
            }

            Apply(_stripesTexture, pixels);
            return _stripesTexture;
        }

        private Texture2D Ensure(Texture2D texture, int width, int height)
        {
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);

            if (texture != null && texture.width == width && texture.height == height)
            {
                return texture;
            }

            Destroy(texture);

            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private void Apply(Texture2D texture, Color[] pixels)
        {
            texture.SetPixels(pixels);
            texture.Apply(false);
        }

        private void Destroy(Texture2D texture)
        {
            if (texture != null)
            {
                Object.DestroyImmediate(texture);
            }
        }

        private void SetBorder(VisualElement element, int width, Color color)
        {
            element.style.borderTopWidth = width;
            element.style.borderRightWidth = width;
            element.style.borderBottomWidth = width;
            element.style.borderLeftWidth = width;
            element.style.borderTopColor = color;
            element.style.borderRightColor = color;
            element.style.borderBottomColor = color;
            element.style.borderLeftColor = color;
        }

        private void SetPadding(VisualElement element, int padding)
        {
            element.style.paddingTop = padding;
            element.style.paddingRight = padding;
            element.style.paddingBottom = padding;
            element.style.paddingLeft = padding;
        }

        private void SetRadius(VisualElement element, float radius)
        {
            element.style.borderTopLeftRadius = radius;
            element.style.borderTopRightRadius = radius;
            element.style.borderBottomLeftRadius = radius;
            element.style.borderBottomRightRadius = radius;
        }

        private void SetScaleMode(VisualElement element, ScaleMode mode)
        {
#if UNITY_2022_2_OR_NEWER
            element.style.backgroundPositionX = BackgroundPropertyHelper.ConvertScaleModeToBackgroundPosition(mode);
            element.style.backgroundPositionY = BackgroundPropertyHelper.ConvertScaleModeToBackgroundPosition(mode);
            element.style.backgroundRepeat = BackgroundPropertyHelper.ConvertScaleModeToBackgroundRepeat(mode);
            element.style.backgroundSize = BackgroundPropertyHelper.ConvertScaleModeToBackgroundSize(mode);
#else
            element.style.unityBackgroundScaleMode = mode;
#endif
        }
    }
}
