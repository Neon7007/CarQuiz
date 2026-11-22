using UnityEngine;

[CreateAssetMenu(fileName = "NewCar", menuName = "CarQuiz/Car")]
public class CarData : ScriptableObject
{
    [Header("Названия")]
    public string brand;
    public string displayName;
    public string[] acceptedAnswers;
    public string[] acceptedBrandAnswers;

    [Header("Картинки")]
    public Sprite hiddenImage;
    public Sprite mediumHiddenImage;
    public Sprite revealedImage;

    [Header("Игра")]
    public Difficulty difficulty;
    [TextArea(3, 8)]
    public string info;
}
