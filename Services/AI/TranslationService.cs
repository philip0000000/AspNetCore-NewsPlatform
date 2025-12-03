using Humanizer.Localisation;
using Newtonsoft.Json;
using System.Text;

namespace AFHP_NewsSite.Services.AI
{
    public class TranslationService : ITranslationService
    {
        // private const string ENDPOINT = "https://afhpnewsfoundry.cognitiveservices.azure.com"; // Doesn't work (404)
        // private const string ENDPOINT = "https://api.cognitive.microsofttranslator.com/"; // Works, Text Translation endpoint
        private const string ENDPOINT = "https://afhpnewsfoundry.cognitiveservices.azure.com/translator/text/v3.0"; // Works, Document Translation endpoint

        // private const string ROUTE = "/translate?api-version=3.0&to=de&to=it&to=ja&to=th";
        private const string ROUTE = "/translate?api-version=3.0&from=en";

        private const string REGION = "swedencentral";

        // List of available languages
        // https://api.cognitive.microsofttranslator.com/languages?api-version=3.0

        // Test in Powershell:
        // Invoke-RestMethod -Method Post -Uri "https://api.cognitive.microsofttranslator.com/translate?api-version=3.0&from=en&to=zh-Hans" -Headers @{"<RESOURCE KEY>"; "Ocp-Apim-Subscription-Region"="swedencentral"} -ContentType "application/json; charset=UTF-8" -Body "[{`"Text`": `"Hello, what is your name?`"}]"

        private readonly IConfiguration _configuration;
        private readonly ILogger _logger;

        private readonly string? _resourceKey = null;

        public TranslationService(
            IConfiguration configuration,
            ILogger<TranslationService> logger)
        {
            _configuration = configuration;
            _logger = logger;

            _resourceKey = _configuration["AI:ResourceKey"];
        }

        // sv = swedish, da = danish, nb = norwegian, de = german
        public async Task<List<string>> TranslateAsync(List<string> inputList, string language = "sv")
        {
            if (_resourceKey == null)
                return inputList;

            var route = $"{ROUTE}&to={language}";
            var translation = await TranslateTextRequestAsync(_resourceKey, ENDPOINT, route, REGION, inputList);

            return translation;
        }

        public async Task<string> TranslateAsync(string text, string language = "sv")
        {
            if (_resourceKey == null)
                return text;

            var route = $"{ROUTE}&to={language}";
            var translation = await TranslateTextRequestAsync(_resourceKey, ENDPOINT, route, REGION, new List<string> { text });

            return translation[0];
        }

        // From Azure, refactored
        // Supports List of strings to one language
        private async Task<List<string>> TranslateTextRequestAsync(string resourceKey, string endpoint, string route, string region, List<string> inputList)
        {
            try
            {
                // object[] body = new object[] { new { Text = inputText } };
                var body = inputList.Select(s => new { Text = s }).ToArray();
                var requestBody = JsonConvert.SerializeObject(body);

                using (var client = new HttpClient())
                using (var request = new HttpRequestMessage())
                {
                    // Build the request.
                    request.Method = HttpMethod.Post;
                    request.RequestUri = new Uri(endpoint + route);
                    request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");
                    request.Headers.Add("Ocp-Apim-Subscription-Key", resourceKey);
                    request.Headers.Add("Ocp-Apim-Subscription-Region", region);

                    // Send the request and get response.
                    HttpResponseMessage response = await client.SendAsync(request).ConfigureAwait(false);

                    // Read response as a string.
                    string result = await response.Content.ReadAsStringAsync();
                    TranslationResult[] deserializedOutput = JsonConvert.DeserializeObject<TranslationResult[]>(result) ?? new TranslationResult[0];

                    // If We only expect one result
                    //var translation = deserializedOutput.FirstOrDefault()?.Translations;
                    //var outputText = translation?.FirstOrDefault()?.Text ?? inputText;
                    //return outputText;

                    // Iterate over the deserialized results.
                    //foreach (TranslationResult item in deserializedOutput)
                    //{
                    //    // Print the detected input language and confidence score.
                    //    // Console.WriteLine("Detected input language: {0} Confidence score: { 1}", o.DetectedLanguage.Language, o.DetectedLanguage.Score);
                    //    // Iterate over the results and print each translation.
                    //    foreach (Translation t in item.Translations)
                    //    {
                    //        Console.WriteLine("Translated to {0}: {1}", t.To, t.Text);
                    //    }
                    //}

                    // Many strings to one language
                    var outputList = new List<string>();
                    for (int i = 0; i < deserializedOutput.Length; i++)
                    {
                        var translation = deserializedOutput[i].Translations.FirstOrDefault(); // Only expect one language
                        outputList.Add(translation?.Text ?? inputList[i]);
                    }

                    return outputList;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError("Http error: {Message}", ex.Message);
            }
            catch (JsonSerializationException ex)
            {
                _logger.LogError("Json error: {Message}", ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError("Unexpected error: {Message}", ex.Message);
            }

            return inputList;
        }

        public List<(string Name, string Code)> Languages { get; set; } =
            new List<(string Name, string Code)>
            {
                ("Afrikaans", "af"),
                ("Arabic", "ar"),
                ("Bangla", "bn"),
                ("Bosnian", "bs"),
                ("Bulgarian", "bg"),
                ("Catalan", "ca"),
                ("Chinese Simplified", "zh-Hans"),
                ("Croatian", "hr"),
                ("Czech", "cs"),
                ("Danish", "da"),
                ("Dutch", "nl"),
                ("Estonian", "et"),
                ("Finnish", "fi"),
                ("French", "fr"),
                ("German", "de"),
                ("Greek", "el"),
                ("Hebrew", "he"),
                ("Hindi", "hi"),
                ("Hmong Daw", "mww"),
                ("Hungarian", "hu"),
                ("Icelandic", "is"),
                ("Indonesian", "id"),
                ("Italian", "it"),
                ("Japanese", "ja"),
                ("Klingon (Latin)", "tlh-Latn"),
                ("Korean", "ko"),
                ("Latvian", "lv"),
                ("Lithuanian", "lt"),
                ("Malay", "ms"),
                ("Maltese", "mt"),
                ("Norwegian", "nb"),
                ("Persian", "fa"),
                ("Polish", "pl"),
                ("Portuguese (Brazil)", "pt"),
                ("Romanian", "ro"),
                ("Russian", "ru"),
                ("Serbian (Latin)", "sr-Latn"),
                ("Slovak", "sk"),
                ("Slovenian", "sl"),
                ("Spanish", "es"),
                ("Swahili", "sw"),
                ("Swedish", "sv"),
                ("Tamil", "ta"),
                ("Thai", "th"),
                ("Turkish", "tr"),
                ("Ukrainian", "uk"),
                ("Urdu", "ur"),
                ("Vietnamese", "vi"),
                ("Welsh", "cy")
            };
    }


    /// <summary>
    /// The C# classes that represents the JSON returned by the Translator Text API.
    /// </summary>
    public class TranslationResult
    {
        public DetectedLanguage DetectedLanguage { get; set; }
        public TextResult SourceText { get; set; }
        public Translation[] Translations { get; set; }
    }

    public class DetectedLanguage
    {
        public string Language { get; set; }
        public float Score { get; set; }
    }

    public class TextResult
    {
        public string Text { get; set; }
        public string Script { get; set; }
    }

    public class Translation
    {
        public string Text { get; set; }
        public TextResult Transliteration { get; set; }
        public string To { get; set; }
        public Alignment Alignment { get; set; }
        public SentenceLength SentLen { get; set; }
    }

    public class Alignment
    {
        public string Proj { get; set; }
    }

    public class SentenceLength
    {
        public int[] SrcSentLen { get; set; }
        public int[] TransSentLen { get; set; }
    }
}
