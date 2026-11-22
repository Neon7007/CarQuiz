using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    enum AnswerMode { ChooseBrand, ChooseModel, Type }

    [Header("Верхняя панель")]
    public TMP_Text ratingText;
    public TMP_Text coinsText;
    public Transform heartsContainer;

    [Header("Игровое поле")]
    public Image carImage;
    public TMP_Text messageText;
    public TMP_Text progressText;

    [Header("Ввод ответа (Hard)")]
    public TMP_InputField answerInput;
    public Button submitButton;

    [Header("Варианты ответа (Easy, Medium)")]
    public GameObject optionsPanel;
    public Button[] optionButtons;

    [Header("Подсказки")]
    public Button hintBrandButton;
    public Button hintRevealButton;
    public int brandHintCost = 10;
    public int revealHintCost = 25;

    [Header("Панель ответа")]
    public GameObject correctPanel;
    public Image correctImage;
    public TMP_Text correctNameText;
    public TMP_Text correctInfoText;

    [Header("Панель конца уровня")]
    public GameObject endPanel;
    public TMP_Text endTitleText;
    public TMP_Text endResultText;

    [Header("Выход из уровня")]
    public GameObject exitPanel;

    [Header("Настройки уровня")]
    public int carsPerLevel = 10;
    public int[] livesPerDifficulty = { 3, 3, 2 };
    public int coinsPerCorrect = 10;
    public int coinsBonusOnWin = 20;
    [Range(0f, 1f)] public float hintScoreMultiplier = 0.7f;

    [Header("Клавиатура (телефон)")]
    public RectTransform[] moveWithKeyboard;
    public float keyboardMargin = 40f;

    [Header("Цвета вариантов ответа")]
    public Color optionWrongColor = new Color(0.9f, 0.28f, 0.3f, 1f);

    int[] ratingWin = { 15, 25, 40 };
    int[] ratingLose = { 10, 15, 20 };

    AnswerMode mode;
    CarData[] allCars;
    List<CarData> cars;
    List<string> currentOptions = new List<string>();
    CarData current;
    int index;
    int lives;
    int correctCount;
    int skippedCount;
    float levelScore;
    bool carBrandHint;
    bool inputLocked;
    bool levelFinished;

    Color optionNormalColor = Color.white;
    Canvas rootCanvas;
    readonly Vector3[] corners = new Vector3[4];
    Vector2[] basePositions;
    float currentShift;
    float revealBaseX;

    static bool IsHard(CarData c) { return c.difficulty == Difficulty.Hard; }
    static bool InPool(CarData c, Difficulty d)
    {
        return d == Difficulty.Hard ? IsHard(c) : !IsHard(c);
    }

    static void SetButtonText(Button b, string text)
    {
        var t = b.GetComponentInChildren<TMP_Text>();
        if (t != null) t.text = text;
    }

    void Start()
    {
        answerInput.onSubmit.AddListener(_ => OnSubmit());

        for (int i = 0; i < optionButtons.Length; i++)
        {
            int idx = i;
            optionButtons[i].onClick.AddListener(() => OnOptionClicked(idx));
        }
        if (optionButtons.Length > 0)
            optionNormalColor = optionButtons[0].image.color;

        rootCanvas = answerInput.GetComponentInParent<Canvas>().rootCanvas;
        if (moveWithKeyboard != null)
            basePositions = moveWithKeyboard.Select(r => r.anchoredPosition).ToArray();
        revealBaseX = hintRevealButton.GetComponent<RectTransform>().anchoredPosition.x;

        Difficulty diff = GameSession.SelectedDifficulty;
        mode = diff == Difficulty.Easy ? AnswerMode.ChooseBrand
             : diff == Difficulty.Medium ? AnswerMode.ChooseModel
             : AnswerMode.Type;
        bool typing = mode == AnswerMode.Type;

        allCars = Resources.LoadAll<CarData>("Cars");
        cars = allCars.Where(c => InPool(c, diff))
                      .OrderBy(c => Random.value)
                      .Take(carsPerLevel)
                      .ToList();

        if (cars.Count == 0)
        {
            Debug.LogError("Нет машин для сложности " + diff);
            SceneManager.LoadScene("MainMenu");
            return;
        }

        lives = livesPerDifficulty[(int)diff];
        for (int i = 0; i < heartsContainer.childCount; i++)
            heartsContainer.GetChild(i).gameObject.SetActive(i < lives);

        answerInput.gameObject.SetActive(typing);
        submitButton.gameObject.SetActive(typing);
        optionsPanel.SetActive(!typing);

        SetButtonText(hintBrandButton, mode == AnswerMode.ChooseModel
            ? $"Открыть (-{brandHintCost})"
            : $"Марка (-{brandHintCost})");
        SetButtonText(hintRevealButton, $"Показать ответ (-{revealHintCost})");

        var placeholder = answerInput.placeholder as TMP_Text;
        if (placeholder != null) placeholder.text = "Марка и модель...";

        index = 0;
        correctCount = 0;
        skippedCount = 0;
        levelScore = 0f;
        correctPanel.SetActive(false);
        endPanel.SetActive(false);
        exitPanel.SetActive(false);

        UpdateTopBar();
        ShowCar();
    }

    void Update()
    {
        if (!BackPressed()) return;

        if (levelFinished) OnMenu();
        else if (exitPanel.activeSelf) OnExitCancel();
        else OnExitClicked();
    }

    bool BackPressed()
    {
    #if ENABLE_INPUT_SYSTEM
            return UnityEngine.InputSystem.Keyboard.current != null
                && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
    #else
            return Input.GetKeyDown(KeyCode.Escape);
    #endif
    }

    void ShowPanel(GameObject panel)
    {
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
    }

    void LateUpdate()
    {
        if (basePositions == null || rootCanvas == null) return;

        float target = 0f;
        if (TouchScreenKeyboard.visible)
        {
            float scale = rootCanvas.scaleFactor;
            float kbPx = TouchScreenKeyboard.area.height;
            if (kbPx < 1f) kbPx = Screen.height * 0.42f;

            answerInput.GetComponent<RectTransform>().GetWorldCorners(corners);
            float baseBottomPx = corners[0].y - currentShift * scale;
            target = Mathf.Max(0f, (kbPx + keyboardMargin * scale - baseBottomPx) / scale);
        }

        currentShift = Mathf.Lerp(currentShift, target, 15f * Time.deltaTime);
        if (Mathf.Abs(currentShift - target) < 0.5f) currentShift = target;

        for (int i = 0; i < moveWithKeyboard.Length; i++)
            moveWithKeyboard[i].anchoredPosition = basePositions[i] + new Vector2(0f, currentShift);
    }

    void ShowCar()
    {
        current = cars[index];

        Sprite start = current.hiddenImage;
        if (mode == AnswerMode.ChooseModel && current.mediumHiddenImage != null)
            start = current.mediumHiddenImage;
        carImage.sprite = start;
        carImage.preserveAspect = true;

        answerInput.text = "";
        messageText.text = "";
        progressText.text = $"Машина {index + 1} / {cars.Count}";

        carBrandHint = false;
        hintBrandButton.interactable = true;
        hintRevealButton.interactable = true;
        inputLocked = false;

        bool leftHint = mode == AnswerMode.Type
            || (mode == AnswerMode.ChooseModel && current.mediumHiddenImage != null);
        hintBrandButton.gameObject.SetActive(leftHint);

        RectTransform rr = hintRevealButton.GetComponent<RectTransform>();
        rr.anchoredPosition = new Vector2(leftHint ? revealBaseX : 0f, rr.anchoredPosition.y);

        if (mode != AnswerMode.Type)
            SetupOptions();
        #if UNITY_EDITOR || UNITY_STANDALONE
        else
            answerInput.ActivateInputField();
        #endif
    }

    string CorrectOption()
    {
        return mode == AnswerMode.ChooseBrand ? current.brand : current.displayName;
    }

    void SetupOptions()
    {
        string correct = CorrectOption();
        IEnumerable<string> pool;

        if (mode == AnswerMode.ChooseBrand)
        {
            pool = allCars.Select(c => c.brand).OrderBy(s => Random.value);
        }
        else
        {
            var sameBrand = allCars.Where(c => c != current && c.brand == current.brand)
                                   .OrderBy(c => Random.value).Take(1).Select(c => c.displayName);
            var common = allCars.Where(c => !IsHard(c))
                                .OrderBy(c => Random.value).Select(c => c.displayName);
            var rest = allCars.OrderBy(c => Random.value).Select(c => c.displayName);
            pool = sameBrand.Concat(common).Concat(rest);
        }

        currentOptions = pool.Where(s => !string.IsNullOrWhiteSpace(s) && s != correct)
                             .Distinct()
                             .Take(optionButtons.Length - 1)
                             .ToList();
        currentOptions.Add(correct);
        currentOptions = currentOptions.OrderBy(s => Random.value).ToList();

        for (int i = 0; i < optionButtons.Length; i++)
        {
            bool has = i < currentOptions.Count;
            optionButtons[i].gameObject.SetActive(has);
            if (!has) continue;

            optionButtons[i].interactable = true;
            optionButtons[i].image.color = optionNormalColor;
            optionButtons[i].GetComponentInChildren<TMP_Text>().text = currentOptions[i];
        }
    }

    void OnOptionClicked(int i)
    {
        if (inputLocked || levelFinished || i >= currentOptions.Count) return;

        if (currentOptions[i] == CorrectOption())
        {
            HandleCorrect();
        }
        else
        {
            optionButtons[i].interactable = false;
            optionButtons[i].image.color = optionWrongColor;
            HandleWrong();
        }
    }

    public void OnSubmit()
    {
        if (mode != AnswerMode.Type || inputLocked || levelFinished) return;

        if (string.IsNullOrWhiteSpace(answerInput.text))
        {
            answerInput.ActivateInputField();
            return;
        }

        answerInput.DeactivateInputField();

        if (AnswerChecker.IsCorrect(answerInput.text, current, false))
            HandleCorrect();
        else
            HandleWrong();
    }

    void UpdateTopBar()
    {
        ratingText.text = "Рейтинг: " + SaveSystem.Data.rating;
        coinsText.text = "Монеты: " + SaveSystem.Data.coins;

        for (int i = 0; i < heartsContainer.childCount; i++)
        {
            Image heart = heartsContainer.GetChild(i).GetComponent<Image>();
            heart.color = i < lives ? Color.white : new Color(0.25f, 0.25f, 0.25f, 0.5f);
        }
    }

    void HandleCorrect()
    {
        float mult = carBrandHint ? hintScoreMultiplier : 1f;
        levelScore += mult;
        correctCount++;

        SaveSystem.Data.coins += Mathf.RoundToInt(coinsPerCorrect * mult);
        SaveSystem.Save();
        UpdateTopBar();
        ShowAnswerPanel("Верно! ");
    }

    void HandleWrong()
    {
        lives--;
        UpdateTopBar();
        answerInput.text = "";

        if (lives <= 0)
        {
            FinishLevel(false);
            return;
        }
        messageText.text = $"Неправильно! Осталось жизней: {lives}";
    }

    void ShowAnswerPanel(string prefix)
    {
        inputLocked = true;
        correctImage.sprite = current.revealedImage;
        correctImage.preserveAspect = true;
        correctNameText.text = prefix + current.displayName;
        correctInfoText.text = current.info;
        ShowPanel(correctPanel);
    }

    public void OnNext()
    {
        correctPanel.SetActive(false);
        index++;

        if (index >= cars.Count) FinishLevel(true);
        else ShowCar();
    }

    public void OnHintBrand()
    {
        if (inputLocked) return;
        if (!TrySpendCoins(brandHintCost)) return;

        carBrandHint = true;
        hintBrandButton.interactable = false;

        if (mode == AnswerMode.ChooseModel)
        {
            carImage.sprite = current.hiddenImage;
            messageText.text = "Открыты дополнительные детали";
        }
        else
        {
            messageText.text = "Марка: " + current.brand;
        }
    }

    public void OnHintReveal()
    {
        if (inputLocked) return;
        if (!TrySpendCoins(revealHintCost)) return;

        skippedCount++;
        answerInput.DeactivateInputField();
        ShowAnswerPanel("Ответ: ");
    }

    bool TrySpendCoins(int cost)
    {
        if (SaveSystem.Data.coins < cost)
        {
            messageText.text = "Не хватает монет!";
            return false;
        }
        SaveSystem.Data.coins -= cost;
        SaveSystem.Save();
        UpdateTopBar();
        return true;
    }

    public void OnExitClicked()
    {
        if (levelFinished) return;
        answerInput.DeactivateInputField();
        ShowPanel(exitPanel);
    }

    public void OnExitCancel()
    {
        exitPanel.SetActive(false);
    }

    public void OnExitConfirm()
    {
        SceneManager.LoadScene("MainMenu");
    }

    void FinishLevel(bool win)
    {
        levelFinished = true;
        inputLocked = true;
        exitPanel.SetActive(false);

        int d = (int)GameSession.SelectedDifficulty;
        float ratio = cars.Count > 0 ? levelScore / cars.Count : 0f;
        int delta;
        int bonusCoins = 0;

        if (win)
        {
            delta = Mathf.RoundToInt((ratingWin[d] + lives * 5) * ratio);
            bonusCoins = Mathf.RoundToInt(coinsBonusOnWin * ratio);
            SaveSystem.Data.coins += bonusCoins;
            endTitleText.text = "Уровень пройден!";
        }
        else
        {
            delta = -ratingLose[d];
            endTitleText.text = "Жизни закончились";
        }

        SaveSystem.Data.rating = Mathf.Max(0, SaveSystem.Data.rating + delta);
        SaveSystem.Save();
        UpdateTopBar();

        string sign = delta >= 0 ? "+" : "";
        string text = $"Угадано: {correctCount} / {cars.Count}\n";
        if (skippedCount > 0) text += $"Пропущено: {skippedCount}\n";
        text += $"Рейтинг: {sign}{delta}";
        if (win && bonusCoins > 0) text += $"\nБонус монет: +{bonusCoins}";
        endResultText.text = text;

        ShowPanel(endPanel);
    }

    public void OnMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}