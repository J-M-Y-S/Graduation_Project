using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public sealed class SingleQuestionPractice : MonoBehaviour
{
    [SerializeField] private Button[] options;
    [SerializeField] private Button submit;
    [SerializeField] private Button results;
    [SerializeField] private GameObject explanation;
    [SerializeField] private Text feedback;
    [SerializeField] private Text score;
    [SerializeField] private Text breakdown;
    [SerializeField] private Text reviewTitle;
    [SerializeField] private Text reviewAnswer;

    [SerializeField] private Text progress, prompt, detail, source, reviewDetail;
    [SerializeField] private Button nextMistake;
    [SerializeField] private GameObject resultPage;

    private const int PerGroup = 2;
    private readonly List<QuizQuestion> round = new List<QuizQuestion>();
    private readonly List<int> mistakes = new List<int>();
    private readonly List<int> answers = new List<int>();
    private int position, reviewIndex;
    private QuizQuestion Current => round[position];
    private int selected;
    private bool submitted;
    private readonly Color neutral = new Color32(239, 243, 240, 255);
    private readonly Color highlight = new Color32(194, 230, 218, 255);
    private readonly Color incorrect = new Color32(249, 218, 213, 255);

    private void Awake()
    {
        for (int i = 0; i < options.Length; i++)
        {
            int index = i;
            options[i].onClick.AddListener(() => SelectOption(index));
        }
        submit.onClick.AddListener(Submit);
        results.onClick.AddListener(Advance);
        nextMistake.onClick.AddListener(() => ShowMistake((reviewIndex + 1) % mistakes.Count));
    }

    private void OnEnable()
    {
        round.Clear();
        mistakes.Clear();
        answers.Clear();
        position = 0;
        foreach (var group in QuizQuestionBank.Groups)
        {
            var pool = new List<QuizQuestion>(group);
            for (int i = 0; i < PerGroup; i++)
            {
                int draw = Random.Range(0, pool.Count);
                round.Add(pool[draw]);
                pool.RemoveAt(draw);
            }
        }
        DisplayQuestion();
    }

    private void DisplayQuestion()
    {
        progress.text = $"{QuizQuestionBank.Categories[position / PerGroup]}   /   第 {position + 1} 题，共 {round.Count} 题";
        prompt.text = Current.Prompt;
        selected = -1;
        submitted = false;
        for (int i = 0; i < options.Length; i++)
        {
            Button option = options[i];
            option.GetComponentInChildren<Text>().text = Choice(Current, i);
            option.interactable = true;
            option.image.color = neutral;
        }
        submit.gameObject.SetActive(true);
        submit.interactable = false;
        results.gameObject.SetActive(false);
        explanation.SetActive(false);
    }

    private static string Choice(QuizQuestion question, int index)
    {
        return $"{(char)('A' + index)}    {question.Choices[index]}";
    }

    private void SelectOption(int index)
    {
        if (submitted) return;
        if (selected >= 0) options[selected].image.color = neutral;
        selected = index;
        options[selected].image.color = highlight;
        submit.interactable = true;
    }

    private void Submit()
    {
        if (submitted || selected < 0) return;
        submitted = true;
        bool correct = selected == Current.Answer;
        answers.Add(selected);
        if (!correct) mistakes.Add(position);
        foreach (Button option in options) option.interactable = false;
        options[selected].image.color = correct ? highlight : incorrect;
        options[Current.Answer].image.color = highlight;
        string letter = ((char)('A' + selected)).ToString();
        char key = (char)('A' + Current.Answer);
        feedback.text = correct ? $"回答正确 · {key}" : $"回答有误 · 你选了 {letter}，正确答案 {key}";
        detail.text = Current.Explanation;
        source.text = "复习：" + Current.Review;
        results.GetComponentInChildren<Text>(true).text = position + 1 == round.Count ? "查看成绩" : "下一题";
        explanation.SetActive(true);
        submit.gameObject.SetActive(false);
        results.gameObject.SetActive(true);
    }

    private void Advance()
    {
        if (!submitted || !gameObject.activeInHierarchy) return;
        if (position + 1 < round.Count)
        {
            position++;
            DisplayQuestion();
            return;
        }
        score.text = $"{round.Count - mistakes.Count} / {round.Count}";
        var lines = new List<string>();
        for (int group = 0; group < QuizQuestionBank.Categories.Length; group++)
        {
            int correct = PerGroup - mistakes.FindAll(index => index / PerGroup == group).Count;
            lines.Add($"{QuizQuestionBank.Categories[group]}     {correct} / {PerGroup}");
        }
        breakdown.text = string.Join("\n", lines);
        nextMistake.gameObject.SetActive(mistakes.Count > 1);
        if (mistakes.Count > 0) ShowMistake(0);
        else
        {
            reviewTitle.text = "全部答对";
            reviewAnswer.text = "本轮没有错题。";
            reviewDetail.text = "";
        }
        resultPage.SetActive(true);
        gameObject.SetActive(false);
    }

    private void ShowMistake(int index)
    {
        reviewIndex = index;
        int item = mistakes[index];
        QuizQuestion question = round[item];
        reviewTitle.text = $"错题回顾  {index + 1} / {mistakes.Count}";
        reviewAnswer.text = $"{question.Prompt}\n你的选择  {Choice(question, answers[item])}\n正确答案  {Choice(question, question.Answer)}";
        reviewDetail.text = $"{question.Explanation}\n复习：{question.Review}";
    }
}
