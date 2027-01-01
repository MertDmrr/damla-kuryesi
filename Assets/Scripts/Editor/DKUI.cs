using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DamlaKuryesi.EditorTools
{
    /// <summary>Editörde arayüz kurmak için yardımcı fonksiyonlar (sahne kurulum aracı kullanır).</summary>
    public static class DKUI
    {
        public static Font TitleFont, BodyFont; // Başlık ve metin yazı tipi
        static Dictionary<string, Sprite> _sprites;

        // RENKLER
        // Oyunun bütün ekranlarında kullanılan renkler
        public static readonly Color Navy = Hex("0A2A4A");
        public static readonly Color Blue = Hex("1565C0");
        public static readonly Color Aqua = Hex("29B6F6");
        public static readonly Color Orange = Hex("FF9F1C");
        public static readonly Color Green = Hex("2EB872");
        public static readonly Color Red = Hex("E94F37");
        public static readonly Color Cream = Hex("FFF8E7");
        public static readonly Color Light = Hex("E3F2FD");

        // "0A2A4A" gibi bir kodu renge çevirir
        public static Color Hex(string h, float a = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            c.a = a;
            return c;
        }

        // Yazı tiplerini ve görselleri bir kez yükler
        public static void LoadAssets()
        {
            TitleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Baloo2_800ExtraBold.ttf");
            BodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Nunito_800ExtraBold.ttf");
            _sprites = new Dictionary<string, Sprite>();
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Art/Sprites" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s != null)
                    _sprites[System.IO.Path.GetFileNameWithoutExtension(path)] = s;
            }
        }

        // Görseli adıyla bulur
        public static Sprite S(string name)
        {
            if (_sprites == null)
                LoadAssets();
            if (_sprites.TryGetValue(name, out var s))
                return s;
            Debug.LogWarning("[DamlaKuryesi] Sprite bulunamadı: " + name);
            return null;
        }

        // TEMEL PARÇALAR
        // Bu kısımdaki kodlar boş nesne, tuval, görsel ve yazı için
        // Boş bir arayüz nesnesi açar
        public static GameObject Obj(string name, Transform parent, params System.Type[] comps)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            if (parent != null)
                go.transform.SetParent(parent, false);
            foreach (var c in comps)
                go.AddComponent(c);
            return go;
        }

        // Nesnenin yerini ve boyunu tutan bileşen
        public static RectTransform RT(Component c) => c.GetComponent<RectTransform>();

        public static RectTransform RT(GameObject g) => g.GetComponent<RectTransform>();

        /// <summary>Tek noktaya sabitle. anchor (0..1), konum ve boyut piksel.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        // Nesneyi üst öğeyi kaplayacak şekilde yayar
        public static RectTransform Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        // Arayüz tuvali oluşturur
        public static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var cs = go.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 0.5f;
            return c;
        }

        // Tıklamaları algılayan nesneyi ekler
        public static void MakeEventSystem()
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            // Editörde Reset() paketin varsayılan UI eylemlerini atar; atanmazsa modül OnEnable'da
            // varsayılan eylemleri kendisi kurar (Input System 1.14 davranışı).
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        // Ekrana görsel koyar
        public static Image Img(Transform parent, string name, string sprite, Color color, bool sliced = false)
        {
            var go = Obj(name, parent, typeof(Image));
            var img = go.GetComponent<Image>();
            img.sprite = string.IsNullOrEmpty(sprite) ? null : S(sprite);
            img.color = color;
            img.raycastTarget = false;
            if (sliced)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
            }
            return img;
        }

        // Dolup boşalan çubuk ya da yay
        public static Image Filled(Transform parent, string name, string sprite, Color color, Image.FillMethod method, int origin)
        {
            // Yatay çubuklar: yuvarlak uçlu maske içinde düz dolgu (uçlar esneyip bozulmaz)
            if (sprite == "bar_fill")
            {
                var clip = Img(parent, name + "Maske", sprite, Color.white, true);
                Stretch(RT(clip));
                clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                parent = clip.transform;
                sprite = "white";
            }
            var img = Img(parent, name, sprite, color);
            img.type = Image.Type.Filled;
            img.fillMethod = method;
            img.fillOrigin = origin;
            img.fillAmount = 1f;
            return img;
        }

        // Ekrana yazı koyar
        public static Text Txt(Transform parent, string name, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool title = false)
        {
            var go = Obj(name, parent, typeof(Text));
            var t = go.GetComponent<Text>();
            t.font = title ? TitleFont : BodyFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.lineSpacing = 1f;
            return t;
        }

        // Yazıya kenar çizgisi ekler
        public static void AddOutline(Graphic g, Color c, float d = 2f)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = c;
            o.effectDistance = new Vector2(d, -d);
        }

        // Yazıya gölge ekler
        public static void AddShadow(Graphic g, Color c, float d = 3f)
        {
            var o = g.gameObject.AddComponent<Shadow>();
            o.effectColor = c;
            o.effectDistance = new Vector2(0, -d);
        }

        /// <summary>Su temalı buton: renkli hap şekli + (isteğe bağlı) ikon + yazı.</summary>
        public static Button Btn(Transform parent, string name, string label, string bgSprite, Vector2 size, int fontSize = 40,
            string icon = null, Color? textColor = null)
        {
            var go = Obj(name, parent, typeof(Image), typeof(Button), typeof(UIButtonFX));
            var img = go.GetComponent<Image>();
            img.sprite = S(bgSprite);
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            RT(go).sizeDelta = size;
            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.7f);
            b.colors = cb;
            Color tc = textColor ?? Color.white;
            float iconSize = Mathf.Min(size.y * 0.5f, 56f);
            if (!string.IsNullOrEmpty(icon))
            {
                var ic = Img(go.transform, "Ikon", icon, tc);
                if (string.IsNullOrEmpty(label))
                    Place(RT(ic), new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(iconSize, iconSize));
                else
                    Place(RT(ic), new Vector2(0f, 0.5f), new Vector2(26 + iconSize * 0.5f, 3), new Vector2(iconSize, iconSize));
            }
            if (!string.IsNullOrEmpty(label))
            {
                var t = Txt(go.transform, "Yazi", label, fontSize, tc, TextAnchor.MiddleCenter, true);
                var rt = RT(t);
                Stretch(rt, string.IsNullOrEmpty(icon) ? 10 : 30 + iconSize, 10, 0, 6);
                if (tc == Color.white)
                    AddShadow(t, new Color(0, 0, 0, 0.25f), 2f);
            }
            return b;
        }

        // Yalnız simgeli düğme
        public static Button IconButton(Transform parent, string name, string bgSprite, string icon, float size,
            Color? iconColor = null)
        {
            var go = Obj(name, parent, typeof(Image), typeof(Button), typeof(UIButtonFX));
            var img = go.GetComponent<Image>();
            img.sprite = S(bgSprite);
            img.type = bgSprite == "circle" ? Image.Type.Simple : Image.Type.Sliced;
            img.raycastTarget = true;
            RT(go).sizeDelta = new Vector2(size, size);
            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            var ic = Img(go.transform, "Ikon", icon, iconColor ?? Color.white);
            Place(RT(ic), new Vector2(0.5f, 0.5f), new Vector2(0, bgSprite == "circle" ? 0 : 3),
                new Vector2(size * 0.52f, size * 0.52f));
            return b;
        }

        /// <summary>Karartma + pencere + başlık + kapat butonu içeren modal panel.</summary>
        public static UIPanel Modal(Transform parent, string name, string title, Vector2 size, Color headerColor,
            out RectTransform window, out Button closeButton, bool withClose = true)
        {
            var root = Obj(name, parent, typeof(Image), typeof(CanvasGroup), typeof(UIPanel));
            Stretch(RT(root));
            var dim = root.GetComponent<Image>();
            dim.color = new Color(0.02f, 0.08f, 0.16f, 0.62f);
            dim.raycastTarget = true;

            var win = Obj("Pencere", root.transform, typeof(Image));
            var wimg = win.GetComponent<Image>();
            wimg.sprite = S("panel");
            wimg.type = Image.Type.Sliced;
            wimg.color = Color.white;
            wimg.raycastTarget = true;
            window = Place(RT(win), new Vector2(0.5f, 0.5f), Vector2.zero, size);

            var header = Img(win.transform, "Baslik", "panel_header", headerColor, true);
            var hrt = RT(header);
            hrt.anchorMin = new Vector2(0, 1);
            hrt.anchorMax = new Vector2(1, 1);
            hrt.pivot = new Vector2(0.5f, 1);
            hrt.offsetMin = new Vector2(10, -104);
            hrt.offsetMax = new Vector2(-10, -10);
            var ht = Txt(header.transform, "BaslikYazi", title, 50, Color.white, TextAnchor.MiddleCenter, true);
            Stretch(RT(ht), 90, 90, 0, 6);
            AddShadow(ht, new Color(0, 0, 0, 0.25f));

            closeButton = null;
            if (withClose)
            {
                closeButton = IconButton(win.transform, "Kapat", "circle", "icon_close", 78, Color.white);
                closeButton.GetComponent<Image>().color = Hex("E94F37");
                Place(RT(closeButton), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(78, 78), new Vector2(1, 1));
            }
            var panel = root.GetComponent<UIPanel>();
            panel.window = window;
            return panel;
        }

        // Kaydırma çubuğu
        public static Slider MakeSlider(Transform parent, string name, Vector2 size)
        {
            var go = Obj(name, parent, typeof(Slider));
            RT(go).sizeDelta = size;
            var bg = Img(go.transform, "Arka", "bar_bg", Hex("CFE3F0"), true);
            Stretch(RT(bg), 0, 0, 12, 12);
            var fillArea = Obj("FillArea", go.transform);
            Stretch(RT(fillArea), 6, 22, 12, 12);
            var fill = Img(fillArea.transform, "Dolgu", "bar_fill", Aqua, true);
            var frt = RT(fill);
            frt.anchorMin = new Vector2(0, 0);
            frt.anchorMax = new Vector2(0, 1);
            frt.sizeDelta = new Vector2(16, 0);
            var handleArea = Obj("HandleArea", go.transform);
            Stretch(RT(handleArea), 20, 20, 3, 3);
            var handle = Img(handleArea.transform, "Tutamak", "circle", Color.white);
            handle.raycastTarget = true;
            var hrt = RT(handle);
            hrt.anchorMin = new Vector2(0, 0);
            hrt.anchorMax = new Vector2(0, 1);
            hrt.sizeDelta = new Vector2(46, 0);
            AddOutline(handle, Hex("1565C0"), 3);
            var s = go.GetComponent<Slider>();
            s.fillRect = frt;
            s.handleRect = hrt;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0;
            s.maxValue = 1;
            s.value = 0.7f;
            return s;
        }

        // Açma kapama kutusu
        public static Toggle MakeToggle(Transform parent, string name)
        {
            var go = Obj(name, parent, typeof(Toggle));
            RT(go).sizeDelta = new Vector2(64, 64);
            var bg = Img(go.transform, "Kutu", "btn_white", Color.white, true);
            bg.raycastTarget = true;
            Stretch(RT(bg));
            var check = Img(bg.transform, "Tik", "icon_check", Green);
            Place(RT(check), new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(46, 46));
            var t = go.GetComponent<Toggle>();
            t.targetGraphic = bg;
            t.graphic = check;
            t.isOn = true;
            return t;
        }

        /// <summary>Etiket + kontrol satırı.</summary>
        public static RectTransform Row(Transform parent, string label, float y, float width, out RectTransform controlSlot)
        {
            var row = Obj("Satir_" + label, parent);
            Place(RT(row), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(width, 76), new Vector2(0.5f, 1f));
            var t = Txt(row.transform, "Etiket", label, 34, Navy, TextAnchor.MiddleLeft, true);
            var trt = RT(t);
            trt.anchorMin = new Vector2(0, 0);
            trt.anchorMax = new Vector2(0.45f, 1);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var slot = Obj("Kontrol", row.transform);
            controlSlot = RT(slot);
            controlSlot.anchorMin = new Vector2(0.45f, 0);
            controlSlot.anchorMax = new Vector2(1, 1);
            controlSlot.offsetMin = Vector2.zero;
            controlSlot.offsetMax = Vector2.zero;
            return RT(row);
        }

        // Kaydırılabilir alan
        public static ScrollRect Scroll(Transform parent, string name, out RectTransform content)
        {
            var go = Obj(name, parent, typeof(Image), typeof(ScrollRect));
            var img = go.GetComponent<Image>();
            img.color = new Color(1, 1, 1, 0.001f);
            img.raycastTarget = true;
            var vp = Obj("Viewport", go.transform, typeof(RectMask2D), typeof(Image));
            Stretch(RT(vp));
            vp.GetComponent<Image>().color = new Color(1, 1, 1, 0.001f);
            var c = Obj("Content", vp.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content = RT(c);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = new Vector2(0, 0);
            content.offsetMax = new Vector2(0, 0);
            var vl = c.GetComponent<VerticalLayoutGroup>();
            vl.childControlHeight = true;
            vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            vl.childForceExpandWidth = true;
            vl.padding = new RectOffset(10, 30, 10, 30);
            vl.spacing = 14;
            c.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = go.GetComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = RT(vp);
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 35f;
            return sr;
        }
    }
}
