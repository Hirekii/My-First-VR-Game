using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ResultsHudController : MonoBehaviour
{
    public GameObject hudRoot;
    public GameObject summaryRoot;

    public TMP_Text progressText;
    public List<TMP_Text> pointRows = new List<TMP_Text>();
    public TMP_Text summaryText;

    public TargetManager targetManager;

    private readonly List<float> distances = new List<float>();

    public void InitRound(int totalPoints)
    {
        distances.Clear();
        if (summaryRoot != null) summaryRoot.SetActive(false);
        if (hudRoot != null) hudRoot.SetActive(true);

        UpdateProgress(0, totalPoints);

        for (int i = 0; i < pointRows.Count; i++)
        {
            if (pointRows[i] == null) continue;
            pointRows[i].text = i < totalPoints
                ? $"Точка {i + 1}: ещё не найдена"
                : string.Empty;
        }
    }

    public void RecordPointResult(int pointIndex, string pointLabel, float errorMeters, string verdict, int completed, int total)
    {
        distances.Add(errorMeters);
        UpdateProgress(completed, total);

        if (pointIndex >= 0 && pointIndex < pointRows.Count && pointRows[pointIndex] != null)
            pointRows[pointIndex].text = $"Точка {pointIndex + 1}: {errorMeters:0.00} м ({verdict})";

        if (completed >= total)
            ShowSummary();
    }

    public void RestartRound()
    {
        if (targetManager != null)
            targetManager.StartNewRound();
        else
            InitRound(pointRows.Count);
    }

    public void ToggleHudVisibility()
    {
        if (hudRoot != null)
            hudRoot.SetActive(!hudRoot.activeSelf);
    }

    private void UpdateProgress(int completed, int total)
    {
        if (progressText != null)
            progressText.text = $"Точки: {completed}/{total}";
    }

    private void ShowSummary()
    {
        if (summaryRoot == null || summaryText == null || distances.Count == 0) return;

        float sum = 0f;
        for (int i = 0; i < distances.Count; i++) sum += distances[i];
        float avg = sum / distances.Count;

        summaryText.text = $"Точек: {distances.Count}\nСредний промах: {avg:0.00} м";
        summaryRoot.SetActive(true);
    }

    [ContextMenu("Debug/Show Test Summary")]
    private void DebugShowTestSummary()
    {
        distances.Clear();
        distances.AddRange(new[] { 1.2f, 3.4f, 0.8f, 6.1f, 2.5f });
        ShowSummary();
    }
}