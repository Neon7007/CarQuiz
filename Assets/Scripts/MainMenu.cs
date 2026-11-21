using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public TMP_Text ratingText;
    public TMP_Text coinsText;

    void Start()
    {
        ratingText.text = "Рейтинг: " + SaveSystem.Data.rating;
        coinsText.text = "Монеты: " + SaveSystem.Data.coins;
    }

    public void SelectDifficulty(int difficulty)
    {
        GameSession.SelectedDifficulty = (Difficulty)difficulty;
        SceneManager.LoadScene("Game");
    }
}
