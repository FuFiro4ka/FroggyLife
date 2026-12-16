using TMPro;
using UnityEngine;

[ExecuteAlways]
public class FrogGuideContent : MonoBehaviour
{
    private static readonly string[] FrogDescriptions =
    {
        "Златка родилась в солнечной роще у старого дуба. Она добрая и всегда помогает тем, кто потерял дорогу. После большого дождя Златка приплыла по ручью к нашему пруду и первой позвала сюда друзей.",
        "Квася выросла в камышовом болоте и с детства не боялась приключений. Когда её дом стало заливать водой, она отправилась искать тихое место. Так Квася нашла наш пруд и осталась жить рядом с новыми друзьями.",
        "Луна родилась у тихой заводи, где по ночам отражаются звёзды. Она любит наблюдать за миром и замечает то, что другие не видят. Однажды туман унёс её далеко от дома, но Луна нашла дорогу к нашему пруду.",
        "Рыжик родилась у тёплых скал и всегда мчалась навстречу новым событиям. Она пустилась вниз по горному ручью, чтобы узнать, куда он ведёт. Ручей привёл Рыжика к нашему пруду, где она теперь делится историями.",
        "Капля появилась на свет у горного озера. Она мечтала узнать, что находится за вершинами, и однажды отправилась в путь по ручью. Путешествие закончилось у нашего пруда, который Капля теперь считает своим новым домом."
    };

    [SerializeField] private bool initialDescriptionLayoutApplied;

    private void OnEnable()
    {
        RefreshGuide();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            RefreshGuide();
    }

    private void RefreshGuide()
    {
        bool applyInitialLayout = !initialDescriptionLayoutApplied;

        for (int i = 0; i < FrogDescriptions.Length; i++)
        {
            Transform card = transform.Find("Card_" + (i + 1));
            if (card == null)
                continue;

            Transform image = card.Find("FrogImage");
            Transform description = card.Find("Name Label");

            if (applyInitialLayout)
                ApplyInitialDescriptionLayout(image, description);

            SetDescription(description, FrogDescriptions[i]);
            Hide(card.Find("Buy"));
            Hide(card.Find("Price Label"));
            Hide(card.Find("Income Label"));
            Hide(card.Find("Status Label"));
        }

        if (applyInitialLayout)
            initialDescriptionLayoutApplied = true;
    }

    private static void ApplyInitialDescriptionLayout(Transform image, Transform description)
    {
        if (image == null || description == null)
            return;

        RectTransform imageRect = image as RectTransform;
        RectTransform descriptionRect = description as RectTransform;
        if (imageRect == null || descriptionRect == null)
            return;

        descriptionRect.anchorMin = new Vector2(0.5f, 0.5f);
        descriptionRect.anchorMax = new Vector2(0.5f, 0.5f);
        descriptionRect.pivot = new Vector2(0f, 0.5f);
        descriptionRect.anchoredPosition = imageRect.anchoredPosition + new Vector2(imageRect.rect.width + 24f, 0f);
        descriptionRect.sizeDelta = new Vector2(1100f, 120f);
    }

    private static void Hide(Transform target)
    {
        if (target != null)
            target.gameObject.SetActive(false);
    }

    private static void SetDescription(Transform target, string description)
    {
        if (target == null)
            return;

        TMP_Text label = target.GetComponent<TMP_Text>();
        if (label == null)
            return;

        label.text = description;
        label.enableWordWrapping = true;
        label.enableAutoSizing = true;
        label.fontSize = 22f;
        label.fontSizeMin = 16f;
        label.fontSizeMax = 22f;
        label.alignment = TextAlignmentOptions.MidlineLeft;
    }
}
