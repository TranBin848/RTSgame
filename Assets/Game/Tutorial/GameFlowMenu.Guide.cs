using UnityEngine;
using UnityEngine.UI;

public sealed partial class GameFlowMenu
{
    TutorialPanel m_Review;
    int m_ReviewPage = -1;

    void InstallFieldGuide()
    {
        var data = Resources.Load<TutorialSequence>("FirstDay");
        if (!data || data.Steps.Length == 0) return;
        var button = new GameObject("Field guide", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
        var rect = (RectTransform)button.transform;
        rect.SetParent(m_PausePanel.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(16, 16);
        rect.sizeDelta = new Vector2(156, 48);
        button.targetGraphic = button.GetComponent<Image>();
        button.image.color = Ink;
        var label = new GameObject("Caption", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(rect, false);
        label.rectTransform.sizeDelta = rect.sizeDelta;
        label.font = data.Font;
        label.fontSize = 24;
        label.color = Gold;
        label.alignment = TextAnchor.MiddleCenter;
        label.text = "Field guide";
        button.onClick.AddListener(NextPage);

        void NextPage()
        {
            int camps = m_Match?.OutpostCount ?? 0;
            bool campaign = m_Match?.UsesCampaignPricing == true;
            int total = data.Steps.Length + data.ExtraPages(camps, campaign).Length;
            if (++m_ReviewPage >= total) { CloseReview(); return; }
            m_Review ??= new TutorialPanel(transform, data, NextPage, CloseReview, true);
            var page = data.Page(m_ReviewPage, camps, campaign);
            string instructions = page.Id == Lesson.Research
                ? "Press T during play to open the Tech Tree. Follow the lines to see which technologies you need. Press T or Esc to return."
                : page.Instructions;
            m_Review.Show(page.Title, instructions, $"{m_ReviewPage + 1} / {total}", true,
                m_ReviewPage == total - 1 ? "Finish" : "Next");
            m_Review.Draw(null, 0);
        }
    }

    void CloseReview()
    {
        m_ReviewPage = -1;
        m_Review.Visible(false);
    }
}
