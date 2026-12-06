using CargoSort.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CargoSort.Game
{
    /// <summary>
    /// The title screen shown when the game opens: a sunset sky with turning sun rays, the current World Tour city's
    /// landmarks on green hills, a road on which a truck loaded with crates drives in, the logo with a subtitle, a
    /// loading bar shaped like a road with a little truck, and "Tap to start". Tapping it (once the bar is full) fades
    /// it out into the level map. Same scene as showSplash() in the web preview (1 preview unit = 3 px from the bottom).
    /// </summary>
    public sealed partial class Hud
    {
        private const float SplashLoadSeconds = 1.7f, SplashFadeSeconds = 0.45f;

        private GameObject splashPanel;
        private CanvasGroup splashGroup;
        private Image splashSky, splashLand, splashTruck, splashMini;
        private RectTransform splashFill, splashRays, splashBarIn;
        private Image[] splashDust;
        private Text splashTap, splashSub;
        private float splashShownAt = -1f, splashFadeStart = -1f;
        private static readonly Color TruckRed = new Color32(0xFF, 0x5A, 0x5A, 0xFF), TruckBlue = new Color32(0x4F, 0x8D, 0xFF, 0xFF), CabYellow = new Color32(0xFF, 0xC2, 0x1F, 0xFF);
        private const float SplashTruckX = -282f, SplashTruckY = 372f;

        public bool SplashVisible => splashPanel != null && splashPanel.activeSelf;

        /// <summary>Preview units (360 x 640, y down) to pixels from the bottom centre.</summary>
        private static Vector2 Unit(float x, float y) => new Vector2((x - 180f) * 3f, (640f - y) * 3f);

        private void BuildSplash(RectTransform safe)
        {
            var root = MakeRect("Splash", safe);
            Stretch(root);
            splashPanel = root.gameObject;
            splashGroup = splashPanel.AddComponent<CanvasGroup>();
            splashSky = splashPanel.AddComponent<Image>();
            var bottom = new Vector2(0.5f, 0);

            // Sun: turning rays, a glow and the disc
            var rays = Img(root, TourArt.Rays(), new Color(1, 1, 1, 0.13f), 0);
            Anchor(rays.rectTransform, bottom, Unit(180, 330), new Vector2(2100, 2100));
            splashRays = rays.rectTransform;
            Anchor(Img(root, TourArt.Glow(), new Color32(0xFF, 0xF0, 0xA8, 0xE6), 0).rectTransform, bottom, Unit(180, 330), new Vector2(660, 660));
            Anchor(Img(root, Art.Circle, new Color32(0xFF, 0xF6, 0xC8, 0xFF), 0).rectTransform, bottom, Unit(180, 330), new Vector2(204, 204));
            Cloud(root, new Vector2(0.17f, 0.62f), 1.4f);
            Cloud(root, new Vector2(0.86f, 0.52f), 1f);
            Cloud(root, new Vector2(0.11f, 0.48f), 0.8f);

            // Land: green strip under the hills, the hills with the landmarks, background trees
            var grass = Img(root, Art.Gradient(TourArt.GrassTop, TourArt.GrassMid), Color.white, 0);
            grass.rectTransform.anchorMin = Vector2.zero; grass.rectTransform.anchorMax = new Vector2(1, 0);
            grass.rectTransform.pivot = new Vector2(0.5f, 0); grass.rectTransform.sizeDelta = new Vector2(0, 80); grass.rectTransform.anchoredPosition = new Vector2(0, 480);
            splashLand = Img(root, null, Color.white, 0);
            splashLand.rectTransform.anchorMin = splashLand.rectTransform.anchorMax = bottom;
            splashLand.rectTransform.pivot = new Vector2((0f - TourArt.LandLeft) / TourArt.LandWidth, 0);
            splashLand.rectTransform.anchoredPosition = new Vector2(-540, 540);
            splashLand.rectTransform.sizeDelta = new Vector2(TourArt.LandWidth * 3, TourArt.LandHeight * 3);
            foreach (var tr in new[] { new Vector3(22, 462, 1.1f), new Vector3(52, 452, 0.8f), new Vector3(338, 458, 1.2f), new Vector3(312, 450, 0.75f) }) SceneTree(root, bottom, Unit(tr.x, tr.y), tr.z);

            // The road and the ground in front of it
            Band(root, 336, 186, new Color32(0x3D, 0x3A, 0x5C, 0xFF));
            Band(root, 504, 18, new Color32(0x5C, 0x5A, 0x7D, 0xFF));
            Band(root, 336, 18, new Color32(0x2B, 0x29, 0x45, 0xFF));
            for (float x = -700; x <= 700; x += 102)
                Anchor(Img(root, Art.Rounded, new Color32(0xFF, 0xD8, 0x4A, 0xFF), 3).rectTransform, bottom, new Vector2(x, 429), new Vector2(54, 12));
            Band(root, 0, 336, new Color32(0x4F, 0xAE, 0x47, 0xFF));
            Band(root, 312, 24, new Color(0, 0, 0, 0.12f));
            SceneTree(root, bottom, Unit(26, 624), 1.3f);
            SceneTree(root, bottom, Unit(336, 632), 1.4f);

            // The truck that drives in, and its dust
            splashDust = new Image[2];
            splashDust[0] = Img(root, Art.Circle, Color.white, 0);
            Anchor(splashDust[0].rectTransform, bottom, Unit(78, 506), new Vector2(60, 60));
            splashDust[1] = Img(root, Art.Circle, Color.white, 0);
            Anchor(splashDust[1].rectTransform, bottom, Unit(64, 500), new Vector2(42, 42));
            splashTruck = Placed(root, TourArt.Truck(TruckRed, CabYellow, new[] { TruckRed, TruckRed, TruckRed }, 2), bottom, new Vector2(SplashTruckX, SplashTruckY), new Vector2(660, 427.5f));

            // Logo and subtitle
            var logo = MakeRect("Logo", root);
            Anchor(logo, new Vector2(0.5f, 1), new Vector2(0, -430), new Vector2(940, 400));
            logo.localRotation = Quaternion.Euler(0, 0, 3f);
            var cargo = MakeText(logo, "CARGO", 230, TextAnchor.MiddleCenter, Art.LogoFont);
            cargo.color = new Color32(0xFF, 0xD2, 0x3A, 0xFF);
            AddOutline(cargo, new Color32(0x7A, 0x3D, 0x00, 0xFF), 9);
            AddShadow(cargo, new Color32(0x7A, 0x3D, 0x00, 0xFF), 20);
            Anchor(cargo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(940, 230));
            var sort = MakeText(logo, "SORT", 190, TextAnchor.MiddleCenter, Art.LogoFont);
            AddOutline(sort, new Color32(0x1B, 0x4A, 0xA3, 0xFF), 9);
            AddShadow(sort, new Color32(0x1B, 0x4A, 0xA3, 0xFF), 20);
            Anchor(sort.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(940, 200));

            var pillEdge = Img(root, Art.Rounded, Color.white, 48);
            Anchor(pillEdge.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -712), new Vector2(560, 104));
            var pill = Img(pillEdge.rectTransform, Art.Rounded, new Color(43 / 255f, 17 / 255f, 112 / 255f, 0.85f), 42);
            Stretch(pill.rectTransform);
            pill.rectTransform.offsetMin = new Vector2(8, 8);
            pill.rectTransform.offsetMax = new Vector2(-8, -8);
            splashSub = MakeText(pill.rectTransform, "", 46, TextAnchor.MiddleCenter, Art.UIFont);
            splashSub.fontStyle = FontStyle.Bold;
            Stretch(splashSub.rectTransform);

            // Loading bar: a little road with a truck driving along it
            var barBack = Img(root, Art.Rounded, Color.white, 30);
            Anchor(barBack.rectTransform, bottom, new Vector2(0, 280), new Vector2(640, 64));
            var barIn = Img(barBack.rectTransform, Art.Rounded, new Color32(0x3D, 0x3A, 0x5C, 0xFF), 24);
            Stretch(barIn.rectTransform);
            barIn.rectTransform.offsetMin = new Vector2(8, 8);
            barIn.rectTransform.offsetMax = new Vector2(-8, -8);
            splashBarIn = barIn.rectTransform;
            for (float x = -280; x <= 280; x += 44)
                Anchor(Img(barIn.rectTransform, Art.Rounded, new Color(1, 0.85f, 0.29f, 0.9f), 2).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(22, 6));
            var fill = Img(barIn.rectTransform, Art.Rounded, new Color(1, 0.7f, 0.16f, 0.92f), 24);
            splashFill = fill.rectTransform;
            splashFill.anchorMin = Vector2.zero;
            splashFill.anchorMax = new Vector2(0, 1);
            splashFill.offsetMin = splashFill.offsetMax = Vector2.zero;
            splashMini = Placed(barBack.rectTransform, TourArt.Truck(TruckBlue, CabYellow, new Color[0]), new Vector2(0, 1), new Vector2(0, -6), new Vector2(132, 86));

            splashTap = MakeText(root, Loc.T("tap_start"), 64, TextAnchor.MiddleCenter, Art.DisplayFont);
            AddOutline(splashTap, Ink, 5);
            Anchor(splashTap.rectTransform, bottom, new Vector2(0, 170), new Vector2(800, 100));
            var version = MakeText(root, "v" + Application.version, 28, TextAnchor.MiddleCenter);
            version.color = new Color(1, 1, 1, 0.8f);
            Anchor(version.rectTransform, bottom, new Vector2(0, 80), new Vector2(400, 44));

            var button = splashPanel.AddComponent<Button>();
            button.targetGraphic = splashSky;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                if (splashFadeStart >= 0f || Time.unscaledTime - splashShownAt < SplashLoadSeconds) return;
                Feedback.Click();
                splashFadeStart = Time.unscaledTime;
            });
            splashPanel.SetActive(false);
        }

        /// <summary>A full-width band of colour from y (pixels from the bottom) up by height.</summary>
        private static void Band(RectTransform root, float y, float height, Color color)
        {
            var band = Img(root, Art.Rounded, color, 0);
            band.rectTransform.anchorMin = Vector2.zero;
            band.rectTransform.anchorMax = new Vector2(1, 0);
            band.rectTransform.pivot = new Vector2(0.5f, 0);
            band.rectTransform.anchoredPosition = new Vector2(0, y);
            band.rectTransform.sizeDelta = new Vector2(0, height);
            band.type = Image.Type.Simple;
            band.sprite = null;
        }

        /// <summary>A tree standing on the ground at pos (preview tree scale k).</summary>
        private static void SceneTree(RectTransform parent, Vector2 anchor, Vector2 pos, float k) =>
            Placed(parent, TourArt.Tree(), anchor, pos, new Vector2(32, 47) * 3f * k);

        /// <summary>A sprite placed by its own pivot (the ground point of a tree or truck).</summary>
        private static Image Placed(RectTransform parent, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var img = Img(parent, sprite, Color.white, 0);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return img;
        }

        /// <summary>Shows the title screen for the current World Tour city. Call once, right after the HUD is built at start-up.</summary>
        public void ShowSplash()
        {
            int tour = Progress.TourCity;
            bool finished = WorldTour.Finished(tour);
            int shown = finished ? WorldTour.Cities.Length - 1 : tour;
            splashSky.sprite = TourArt.Sky3(shown);
            splashSky.color = Color.white;
            splashLand.sprite = TourArt.Land(shown, WorldTour.AllBuilt, 1.9f);
            splashSub.text = Loc.T("splash_sub");
            splashTap.text = Loc.T("tap_start");
            splashTap.gameObject.SetActive(false);
            splashFill.anchorMax = new Vector2(0, 1);
            splashGroup.alpha = 1f;
            splashShownAt = Time.unscaledTime;
            splashFadeStart = -1f;
            splashPanel.SetActive(true);
            splashPanel.transform.SetAsLastSibling();
            UpdateSplash();
        }

        private void UpdateSplash()
        {
            if (!SplashVisible) return;
            float t = Time.unscaledTime - splashShownAt;
            float load = Mathf.Clamp01(1f - Mathf.Pow(1f - Mathf.Clamp01(t / SplashLoadSeconds), 3f));
            splashFill.anchorMax = new Vector2(load, 1);
            float barWidth = splashBarIn.rect.width;
            splashMini.rectTransform.anchoredPosition = new Vector2(8 + barWidth * load - 104, -6);
            splashRays.localRotation = Quaternion.Euler(0, 0, -t * 4.5f);

            // The truck drives in (0.25 s to 1.85 s), then bounces twice; the dust puffs when it stops.
            float drive = Mathf.Clamp01((t - 0.25f) / 1.6f), ease = 1f - Mathf.Pow(1f - drive, 3f);
            float bump = t > 1.85f && t < 2.55f ? Mathf.Abs(Mathf.Sin((t - 1.85f) / 0.35f * Mathf.PI)) * 12f : 0f;
            splashTruck.rectTransform.anchoredPosition = new Vector2(SplashTruckX - 1100f * (1f - ease), SplashTruckY + bump);
            float puff = Mathf.Clamp01((t - 1.55f) / 0.9f);
            for (int i = 0; i < splashDust.Length; i++)
            {
                splashDust[i].color = new Color(1, 1, 1, puff <= 0f ? 0f : 0.9f * (1f - puff));
                splashDust[i].rectTransform.localScale = Vector3.one * (0.5f + 0.9f * puff);
            }

            bool ready = t >= SplashLoadSeconds;
            splashTap.gameObject.SetActive(ready);
            if (ready) splashTap.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5.5f));
            if (splashFadeStart >= 0f)
            {
                float k = (Time.unscaledTime - splashFadeStart) / SplashFadeSeconds;
                splashGroup.alpha = 1f - Mathf.Clamp01(k);
                if (k >= 1f) { splashPanel.SetActive(false); splashFadeStart = -1f; }
            }
        }
    }
}
