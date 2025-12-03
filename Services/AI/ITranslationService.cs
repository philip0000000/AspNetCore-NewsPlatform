namespace AFHP_NewsSite.Services.AI
{
    public interface ITranslationService
    {
        List<(string Name, string Code)> Languages { get; set; }

        public Task<List<string>> TranslateAsync(List<string> inputList, string language = "sv");

        Task<string> TranslateAsync(string text, string language = "sv");
    }
}
