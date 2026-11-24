using UnityEngine;
using TMPro;

public class GameplayManager : MonoBehaviour
{
    [SerializeField] private TMP_Text UI_ScoreText;
    [SerializeField] private string ScoreText;
    private int currentScore;

    public void TargetHit(int ringNumber)
    {
        switch (ringNumber)
        {
            case 0:
                currentScore += 10;
                break;
            case 1:
                currentScore += 8;
                break;
            case 2:
                currentScore += 6;
                break;
            case 3:
                currentScore += 4;
                break;
            case 4:
                currentScore += 2;
                break;

        }

        UpdateScore();
    }

    private void UpdateScore()
    {
        UI_ScoreText.text = ScoreText + currentScore.ToString();
    }
}
