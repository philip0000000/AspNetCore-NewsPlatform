using Azure.Data.Tables;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    public class PollController : Controller
    {
        private readonly TableClient _tableClient;

        public PollController(TableClient tableClient)
        {
            _tableClient = tableClient;
        }
        [HttpPost]
        public async Task<IActionResult> Vote(string topic)
        {
            
            // Try to find existing entity for this topic
            var existing = _tableClient.Query<PollVoteEntity>(x => x.Topic == topic).FirstOrDefault();

            if (existing != null)
            {
                existing.VoteCount++;
                await _tableClient.UpdateEntityAsync(existing, existing.ETag, TableUpdateMode.Replace);
            }
            else
            {
                var entity = new PollVoteEntity
                {
                    PartitionKey = "Poll",
                    RowKey = Guid.NewGuid().ToString(),
                    Topic = topic,
                    VoteCount = 1
                };
                await _tableClient.AddEntityAsync(entity);
            }

            return RedirectToAction("Results");
        }


        public IActionResult Results()
        {
            var votes = _tableClient.Query<PollVoteEntity>().ToList();
            return View(votes);
        }
    }

}


