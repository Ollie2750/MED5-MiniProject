using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class GameplayManager : MonoBehaviour
{
    [Header("Score")]
    [SerializeField] private TMP_Text[] UI_ScoreText;
    [SerializeField] private string ScoreText;
    private int currentScore;

    [Header("Target Spawn Locations")]
    [SerializeField] private Transform[] BeachSpawns;
    [SerializeField] private Transform[] WinterSpawns;
    [SerializeField] private Transform[] HauntedSpawns;
    [SerializeField] private Transform[] ForrestSpawns;
    [SerializeField] private Transform[] LavaSpawns;

    [Header("Targets")]
    [SerializeField] private GameObject BeachTarget;
    [SerializeField] private GameObject WinterTarget;
    [SerializeField] private GameObject HauntedTarget;
    [SerializeField] private GameObject ForrestTarget;
    [SerializeField] private GameObject LavaTarget;
    private int targetHitCount = 0;

    [Header("Reset Things")]
    [SerializeField] private GameObject startTargetParticals;
    [SerializeField] private Target[] startTargetRings;
    [SerializeField] private TMP_Text startTargetText;
    [SerializeField] private string restartText;
    



    
    public void StartGame()
    {
        int rand = Random.Range(0, BeachSpawns.Length);
        BeachTarget.transform.position = BeachSpawns[rand].position;
        BeachTarget.transform.rotation = BeachSpawns[rand].rotation;

        rand = Random.Range(0, WinterSpawns.Length);
        WinterTarget.transform.position = WinterSpawns[rand].position;
        WinterTarget.transform.rotation = WinterSpawns[rand].rotation;

        rand = Random.Range(0, HauntedSpawns.Length);
        HauntedTarget.transform.position = HauntedSpawns[rand].position;
        HauntedTarget.transform.rotation = HauntedSpawns[rand].rotation;

        rand = Random.Range(0, ForrestSpawns.Length);
        ForrestTarget.transform.position = ForrestSpawns[rand].position;
        ForrestTarget.transform.rotation = ForrestSpawns[rand].rotation;

        rand = Random.Range(0, LavaSpawns.Length);
        LavaTarget.transform.position = LavaSpawns[rand].position;
        LavaTarget.transform.rotation = LavaSpawns[rand].rotation;

        BeachTarget.SetActive(true);
        WinterTarget.SetActive(true);
        HauntedTarget.SetActive(true);
        ForrestTarget.SetActive(true);
        LavaTarget.SetActive(true);
    }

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
        targetHitCount++;
        UpdateScore();

        if(targetHitCount == 6)
        {
            startTargetParticals.SetActive(false);
            foreach(Target t in startTargetRings)
            {
                t.Reset();
            }
            startTargetText.text = restartText;
        }
    }

    private void UpdateScore()
    {
        foreach(TMP_Text t in UI_ScoreText)
        {
            t.text = ScoreText + currentScore.ToString();
        }
    }

    
}
