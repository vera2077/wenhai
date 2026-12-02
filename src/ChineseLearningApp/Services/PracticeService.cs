using ChineseLearningApp.Models;

namespace ChineseLearningApp.Services;

public sealed class PracticeService
{
    public List<PracticeQuestion> Build(Lesson lesson, int count = 10)
    {
        var pool = new List<PracticeQuestion>();
        var sentencePool = new List<PracticeQuestion>();
        var vocab = lesson.Vocabulary;

        foreach (var v in vocab)
        {
            var key = lesson.Id + ":" + v.Id;
            pool.Add(Make(key, Skill.Recognition, v.Hanzi, v.Pinyin,
                vocab.Select(x => x.English).Distinct().ToList(), v.English, v,
                "What does this word mean?"));
            pool.Add(Make(key, Skill.Meaning, v.English, "Choose the Chinese word",
                vocab.Select(x => x.Hanzi).Distinct().ToList(), v.Hanzi, v,
                "Which Chinese word matches this meaning?"));
            pool.Add(Make(key, Skill.Pinyin, v.Hanzi, v.English,
                vocab.Select(x => x.Pinyin).Distinct().ToList(), v.Pinyin, v,
                "Which pinyin is correct?"));
        }

        foreach (var sentence in lesson.Sentences)
        {
            var target = vocab
                .Where(v => sentence.Hanzi.Contains(v.Hanzi, StringComparison.Ordinal))
                .OrderByDescending(v => v.Hanzi.Length)
                .FirstOrDefault();
            if (target == null) continue;
            var gapQuestion = MakeSentenceGap(lesson.Id, sentence, target, vocab);
            if (gapQuestion != null) sentencePool.Add(gapQuestion);
        }

        // Keep a few sentence-completion questions in every session, then fill
        // the rest from the word-level pool.
        var sentenceTake = Math.Min(3, Math.Min(count, sentencePool.Count));
        var result = pool.OrderBy(_ => Guid.NewGuid()).Take(count - sentenceTake).ToList();
        result.AddRange(sentencePool.OrderBy(_ => Guid.NewGuid()).Take(sentenceTake));
        return result.OrderBy(_ => Guid.NewGuid()).ToList();
    }

    private static PracticeQuestion? MakeSentenceGap(
        string lessonId, ExampleSentence sentence, VocabItem target, List<VocabItem> vocab)
    {
        var index = sentence.Hanzi.IndexOf(target.Hanzi, StringComparison.Ordinal);
        if (index < 0) return null;

        var prompt = sentence.Hanzi.Remove(index, target.Hanzi.Length).Insert(index, "＿＿");
        var options = new List<string> { target.Hanzi };
        options.AddRange(vocab.Select(x => x.Hanzi)
            .Where(o => o != target.Hanzi)
            .Distinct()
            .OrderBy(_ => Guid.NewGuid())
            .Take(3));
        options = options.OrderBy(_ => Guid.NewGuid()).ToList();

        return new PracticeQuestion
        {
            ItemKey = lessonId + ":" + target.Id,
            Skill = Skill.Recognition,
            Prompt = prompt,
            Subtext = "Complete the sentence — " + sentence.English,
            Options = options,
            CorrectAnswer = target.Hanzi,
            Explanation = "The missing word is " + target.Hanzi + " (" + target.Pinyin + ") = "
                          + target.English + ". Full sentence: " + sentence.Hanzi + " (" + sentence.Pinyin + ")",
            Audio = sentence.Audio
        };
    }

    private static PracticeQuestion Make(
        string key, Skill skill, string prompt, string subtext,
        List<string> allOptions, string correct, VocabItem v, string explanation)
    {
        var distractors = allOptions
            .Where(o => o != correct)
            .Distinct()
            .OrderBy(_ => Guid.NewGuid())
            .Take(3)
            .ToList();

        var options = new List<string> { correct };
        options.AddRange(distractors);
        options = options.OrderBy(_ => Guid.NewGuid()).ToList();

        return new PracticeQuestion
        {
            ItemKey = key,
            Skill = skill,
            Prompt = prompt,
            Subtext = subtext,
            Options = options,
            CorrectAnswer = correct,
            Explanation = explanation + "  " + v.Hanzi + " (" + v.Pinyin + ") = " + v.English,
            Audio = v.Audio
        };
    }
}
