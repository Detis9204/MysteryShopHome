using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

// UI Toolkit 화면 조각을 만드는 작은 도우미. 모양은 Assets/UI/Game.uss의 클래스 이름으로 정한다.
namespace MysteryShop.Presentation.UI
{
    public static class Ui
    {
        public static VisualElement Box(params string[] classes)
        {
            var e = new VisualElement();
            foreach (var c in classes) e.AddToClassList(c);
            return e;
        }

        public static Label Text(string text, params string[] classes)
        {
            var label = new Label(text);
            label.AddToClassList("text");
            foreach (var c in classes) label.AddToClassList(c);
            return label;
        }

        // 버튼을 누를 때 부를 것(소리 자리, 08 5-3). 화면이 버튼 효과음을 걸어 둔다
        public static Action Clicked;

        static Action WithSound(Action onClick) => () => { Clicked?.Invoke(); onClick?.Invoke(); };

        public static UnityEngine.UIElements.Button Button(string text, Action onClick, params string[] classes)
        {
            var button = new UnityEngine.UIElements.Button(WithSound(onClick)) { text = text };
            foreach (var c in classes) button.AddToClassList(c);
            return button;
        }

        // 그림 버튼(docs/08-ui.md 5-1): 바탕 그림 + 아이콘 그림 + 글자, 세 겹. 글자는 그림에 넣지 않는다.
        // 바탕 그림은 종류(kind)에 따라 Game.uss가 상태별(기본·마우스 올림·누름·못 누름)로 정하고,
        // 아이콘은 그림 목록에서 찾은 것을 넣는다(없으면 글자만).
        public static UnityEngine.UIElements.Button ArtButton(string kind, string label, Texture2D icon, Action onClick)
        {
            var button = new UnityEngine.UIElements.Button(WithSound(onClick));
            button.AddToClassList("art-button");
            button.AddToClassList($"art-button-{kind}");
            var bg = Box("art-bg");
            bg.pickingMode = PickingMode.Ignore;
            button.Add(bg);
            if (icon != null)
            {
                var picture = Box("art-icon");
                picture.style.backgroundImage = new StyleBackground(icon);
                picture.pickingMode = PickingMode.Ignore;
                button.Add(picture);
            }
            var text = Text(label, "art-label");
            text.pickingMode = PickingMode.Ignore;
            button.Add(text);
            return button;
        }

        // 2번 큰 진행 버튼(docs/08-ui.md 5-1): 화면마다 하나 두는 '다음으로 넘어가는' 버튼. 아이콘 없이 바탕 + 글자.
        public static UnityEngine.UIElements.Button GoButton(string label, Action onClick, params string[] classes)
        {
            var button = ArtButton("go", label, null, onClick);
            foreach (var c in classes) button.AddToClassList(c);
            return button;
        }

        // 3번 알약 버튼(docs/08-ui.md 5-1): 위쪽 띠의 작은 버튼. 켜 둔 것·고른 탭은 호출한 쪽이 "pill-on"을 붙인다.
        public static UnityEngine.UIElements.Button PillButton(string label, Action onClick) =>
            ArtButton("pill", label, null, onClick);

        // 4번 대답·선택지(docs/08-ui.md 5-1): 대화창 위에 세로로 쌓는 넓은 칸. 글자는 왼쪽 맞춤.
        public static UnityEngine.UIElements.Button ChoiceButton(string label, Action onClick) =>
            ArtButton("choice", label, null, onClick);

        // 5번 탭(docs/08-ui.md 5-1): 어두운 판 위의 작은 알약. 고른 탭이면 "tab-on"을 붙인다.
        public static UnityEngine.UIElements.Button TabButton(string label, Action onClick, bool on = false)
        {
            var button = ArtButton("tab", label, null, onClick);
            if (on) button.AddToClassList("tab-on");
            return button;
        }

        // 6번 카드(docs/08-ui.md 5-1): 카드 틀 그림만 두고, 안의 내용은 부르는 쪽이 Add로 얹는다.
        // variant: null = 보통 카드, "dusk" = 저녁 일정 칸, "slot" = 빈 일정 칸. on = 고른 카드.
        public static UnityEngine.UIElements.Button CardButton(Action onClick, bool on = false, string variant = null, params string[] classes)
        {
            var button = new UnityEngine.UIElements.Button(WithSound(onClick));
            button.AddToClassList("art-button");
            button.AddToClassList("art-button-card");
            if (variant != null) button.AddToClassList($"card-{variant}");
            if (on) button.AddToClassList("card-on");
            foreach (var c in classes) button.AddToClassList(c);
            var bg = Box("art-bg");
            bg.pickingMode = PickingMode.Ignore;
            button.Add(bg);
            return button;
        }

        // 7번 일반 버튼(docs/08-ui.md 5-1): 나머지 모든 버튼. 고른 것은 "btn-on", 작은 창의 닫기·취소는 "btn-small".
        public static UnityEngine.UIElements.Button PlainButton(string label, Action onClick, params string[] classes)
        {
            var button = ArtButton("btn", label, null, onClick);
            foreach (var c in classes) button.AddToClassList(c);
            return button;
        }

        // 시안 C(docs/08-ui.md 4-1): 물건 그림 메달 버튼 — 메달 바탕(상태별) + 물건 그림 + 아래 이름. 글자는 그림에 넣지 않는다.
        public static UnityEngine.UIElements.Button MedalButton(string label, Texture2D picture, Action onClick) =>
            ArtButton("medal", label, picture, onClick);

        // 리본 제목(양끝 제비꼬리). 글자는 따로
        public static VisualElement Ribbon(string text)
        {
            var ribbon = Box("ribbon");
            ribbon.pickingMode = PickingMode.Ignore;
            ribbon.Add(Text(text, "ribbon-text"));
            return ribbon;
        }

        // 판 제목 + 장식 구분선(UI 테마 2차, docs/06-art.md): 선 ─ 놋쇠 마름모 ─ 선. 장식 그림은 Game.uss가 정한다.
        public static VisualElement Heading(string text)
        {
            var heading = Box("heading");
            heading.Add(Text(text, "text-head"));
            heading.Add(Divider());
            return heading;
        }

        public static VisualElement Divider()
        {
            var row = Box("divider");
            row.pickingMode = PickingMode.Ignore;
            row.Add(Box("divider-line"));
            row.Add(Box("divider-ornament"));
            row.Add(Box("divider-line"));
            return row;
        }

        // 그림 버튼의 글자 칸(글자 크기·정렬을 버튼마다 바꿀 때)
        public static Label ArtLabel(UnityEngine.UIElements.Button button) => button.Q<Label>(className: "art-label");

        // 막대: 값 / 최대를 폭으로 보여 준다.
        public static VisualElement Bar(int value, int max, Color color)
        {
            var bar = Box("bar", "grow");
            var fill = Box("bar-fill");
            float ratio = max > 0 ? Mathf.Clamp01(value / (float)max) : 0;
            if (value > 0) ratio = Mathf.Max(ratio, 0.03f);   // 0보다 크면 조금이라도 보이게(04 247, 화면 그리기 값)
            fill.style.width = Length.Percent(ratio * 100f);
            fill.style.backgroundColor = color;
            bar.Add(fill);
            return bar;
        }

        // 네 모서리를 같은 값으로 둥글게
        public static T Round<T>(this T e, float radius) where T : VisualElement
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = radius;
            return e;
        }

        public static T With<T>(this T parent, params VisualElement[] children) where T : VisualElement
        {
            foreach (var child in children)
                if (child != null) parent.Add(child);
            return parent;
        }
    }
}
