using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public sealed class SingleQuestionPractice : MonoBehaviour
{
    [SerializeField] private Button[] options;
    [SerializeField] private Text[] optionLetters;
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
    [SerializeField] private InputField blank;
    private readonly List<string> answers = new List<string>();
    private int position, reviewIndex;
    private QuizQuestion Current => round[position];
    private int selected;
    private bool submitted;
    private readonly Color neutral = new Color32(240, 246, 242, 255);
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
        blank.onValueChanged.AddListener(value =>
        {
            if (!submitted && Current.IsBlank)
                submit.interactable = !string.IsNullOrWhiteSpace(value);
        });
        results.onClick.AddListener(Advance);
        nextMistake.onClick.AddListener(() => ShowMistake((reviewIndex + 1) % mistakes.Count));
    }

    private void OnEnable()
    {
        round.Clear();
        mistakes.Clear();
        answers.Clear();
        position = 0;
        var banks = new[] { QuizQuestionBank.Groups, QuizQuestionBank.Judgments, QuizQuestionBank.Blanks };
        // 每个知识类别轮流跳过一种题型，使每种题型恰好出现两次。
        int offset = Random.Range(0, banks.Length);
        int direction = Random.value < 0.5f ? 1 : 2;
        for (int group = 0; group < QuizQuestionBank.Categories.Length; group++)
        {
            int first = (offset + group * direction) % banks.Length;
            int order = Random.Range(0, 2);
            for (int i = 0; i < PerGroup; i++)
            {
                int type = (first + (i + order) % PerGroup) % banks.Length;
                var pool = banks[type][group];
                round.Add(pool[Random.Range(0, pool.Length)]);
            }
        }
        DisplayQuestion();
    }

    private void DisplayQuestion()
    {
        progress.text = $"第 {position + 1} / {round.Count} 题　　{QuizQuestionBank.Categories[position / PerGroup]}  ·  {Current.TypeName}";
        prompt.text = Current.Prompt;
        selected = -1;
        submitted = false;
        blank.gameObject.SetActive(Current.IsBlank);
        blank.SetTextWithoutNotify("");
        blank.interactable = true;
        blank.image.color = neutral;
        for (int i = 0; i < options.Length; i++)
        {
            Button option = options[i];
            option.gameObject.SetActive(i < Current.Choices.Length);
            if (!option.gameObject.activeSelf) continue;
            optionLetters[i].text = Current.Choices.Length == 4 ? ((char)('A' + i)).ToString() : "";
            option.GetComponentInChildren<Text>().text = Current.Choices[i];
            option.interactable = true;
            option.image.color = neutral;
        }
        submit.gameObject.SetActive(true);
        submit.interactable = false;
        results.gameObject.SetActive(false);
        explanation.SetActive(false);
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
        if (submitted || (Current.IsBlank ? string.IsNullOrWhiteSpace(blank.text) : selected < 0)) return;
        submitted = true;
        bool correct = Current.IsBlank ? Current.Accepts(blank.text) : selected == Current.Answer;
        answers.Add(Current.IsBlank ? blank.text.Trim() : Current.Label(selected));
        if (!correct) mistakes.Add(position);
        foreach (Button option in options) option.interactable = false;
        string key = Current.Key;
        if (Current.IsBlank)
        {
            blank.DeactivateInputField();
            blank.interactable = false;
            blank.image.color = correct ? highlight : incorrect;
        }
        else
        {
            options[selected].image.color = correct ? highlight : incorrect;
            options[Current.Answer].image.color = highlight;
            if (Current.Choices.Length == 4) key = key.Substring(0, 1);
        }
        feedback.text = correct ? $"回答正确 · {key}" : $"回答有误 · 正确答案：{key}";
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
            lines.Add($"{QuizQuestionBank.Categories[group].PadRight(8, '　')}{correct} / {PerGroup}");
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
        reviewAnswer.supportRichText = false;
        reviewAnswer.text = $"{question.Prompt}\n你的答案  {answers[item]}\n正确答案  {question.Key}";
        reviewDetail.text = $"{question.Explanation}\n复习：{question.Review}";
    }
}
