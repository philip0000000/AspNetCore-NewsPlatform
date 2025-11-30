using Newtonsoft.Json;
using System.Text;
using static System.Net.WebRequestMethods;

namespace AFHP_NewsSite.Services.AI
{
    public class TranslationService
    {
        // private const string ENDPOINT = "https://gr14foundryservice.cognitiveservices.azure.com"; // Doesn't work (404)
        // private const string ENDPOINT = "https://api.cognitive.microsofttranslator.com/"; // Works
        private const string ENDPOINT = "https://gr14foundryservice.cognitiveservices.azure.com/translator/text/v3.0";

        // private const string ROUTE = "/translate?api-version=3.0&to=de&to=it&to=ja&to=th";
        private const string ROUTE = "/translate?api-version=3.0&from=en";

        private const string REGION = "swedencentral";

        // List of available languages
        // https://api.cognitive.microsofttranslator.com/languages?api-version=3.0

        // Powershell:
        // Invoke-RestMethod -Method Post -Uri "https://api.cognitive.microsofttranslator.com/translate?api-version=3.0&from=en&to=zh-Hans" -Headers @{"<RESOURCE KEY>"; "Ocp-Apim-Subscription-Region"="swedencentral"} -ContentType "application/json; charset=UTF-8" -Body "[{`"Text`": `"Hello, what is your name?`"}]"

        private readonly IConfiguration _configuration;
        private readonly ILogger _logger;
        public TranslationService(
            IConfiguration configuration,
            ILogger<TranslationService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<List<string>> Translate(List<string> inputList, string language = "de") // sv = swedish, da = danish, nb = norwegian
        {
            var resourceKey = _configuration["Translation:ResourceKey"];
            if (resourceKey == null)
                return inputList;

            var route = $"{ROUTE}&to={language}";
            var translation = await TranslateTextRequest(resourceKey, ENDPOINT, route, REGION, inputList);

            return translation;
        }

        //public async Task<string> Translate(string text, string language = "de") // sv = swedish, da = danish, nb = norwegian
        //{
        //    var resourceKey = _configuration["Translation:ResourceKey"];
        //    if (resourceKey == null)
        //        return text;

        //    var route = $"{ROUTE}&to={language}";
        //    var translation = await TranslateTextRequest(resourceKey, ENDPOINT, route, REGION, text);

        //    return translation;
        //}

        // From Azure, refactored
        private async Task<List<string>> TranslateTextRequest(string resourceKey, string endpoint, string route, string region, List<string> inputList)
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

                    // Many strings to one languge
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
