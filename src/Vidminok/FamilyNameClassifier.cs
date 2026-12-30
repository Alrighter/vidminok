namespace Vidminok;

static partial class FamilyNameClassifier
{
    const string Alphabet = "абвгґдеєжзиіїйклмнопрстуфхцчшщьюя";
    const int WordLength = 20;
    const int Units = 16;

    static readonly Lazy<Dictionary<string, WordClass>> exceptions = new(() =>
    {
        var result = new Dictionary<string, WordClass>(StringComparer.Ordinal);
        foreach (var word in NounExceptions.Split(' ')) result[word] = WordClass.Noun;
        foreach (var word in AdjectiveExceptions.Split(' ')) result[word] = WordClass.Adjective;
        return result;
    });

    public static WordClass Classify(string familyName)
    {
        var word = familyName.ToLowerInvariant();
        return exceptions.Value.TryGetValue(word, out var known) ? known : Predict(word);
    }

    static WordClass Predict(string word)
    {
        var state = new float[Units];
        var next = new float[Units];
        for (var position = word.Length - WordLength; position < word.Length; position++)
        {
            var letter = position < 0 ? 0 : Alphabet.IndexOf(word[position]) + 1;
            for (var unit = 0; unit < Units; unit++)
            {
                var sum = Bias[unit];
                for (var i = 0; i < Units; i++)
                    sum += Embeddings[letter * Units + i] * Kernel[i * Units + unit] + state[i] * RecurrentKernel[i * Units + unit];
                next[unit] = Math.Max(0, sum);
            }
            (state, next) = (next, state);
        }
        var output = DenseBias[0];
        for (var i = 0; i < Units; i++) output += state[i] * DenseKernel[i];
        return output >= 0 ? WordClass.Noun : WordClass.Adjective;
    }
}
