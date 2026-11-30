using System.Buffers;
using System.Globalization;
using BenchmarkDotNet.Attributes;

namespace BenchMark.BenchMark
{
    [MemoryDiagnoser]
    public class FirstLineConverterBenchmark
    {
        private static readonly SearchValues<char> LineEndings = SearchValues.Create(['\r', '\n', '\u0085', (char)0x2028, (char)0x2029]);

        // Longueur du texte avant la première fin de ligne
        [Params(16, 1_000, 100_000)]
        public int PrefixLength;

        private string _text = string.Empty;
        private object? _result;

        [GlobalSetup]
        public void Setup()
        {
            var prefix = new string('a', PrefixLength);
            var tail = string.Concat(Enumerable.Repeat("ligne\r\n", 100));
            _text = prefix + "\r\n" + tail;
        }

        [Benchmark(Baseline = true)]
        public void ReplaceLineEndingsThenIndexOf()
        {
            _result = ConvertOriginal(_text, typeof(string), null, CultureInfo.InvariantCulture);
        }

        [Benchmark]
        public void SearchValuesIndexOfAny()
        {
            _result = ConvertOptimized(_text, typeof(string), null, CultureInfo.InvariantCulture);
        }

        public static object? ConvertOriginal(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not string text)
            {
                return value;
            }

            var normalizedText = text.ReplaceLineEndings("\n");
            var firstNewLineIndex = normalizedText.IndexOf('\n');

            return firstNewLineIndex >= 0
                ? normalizedText[..firstNewLineIndex]
                : normalizedText;
        }

        public static object? ConvertOptimized(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not string text)
            {
                return value;
            }

            var firstNewLineIndex = text.AsSpan().IndexOfAny(LineEndings);

            return firstNewLineIndex >= 0
                ? text[..firstNewLineIndex]
                : text;
        }
    }
}
