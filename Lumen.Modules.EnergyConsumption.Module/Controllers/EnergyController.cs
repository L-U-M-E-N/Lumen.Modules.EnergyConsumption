using Lumen.Modules.EnergyConsumption.Common.Models;
using Lumen.Modules.EnergyConsumption.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Lumen.Modules.EnergyConsumption.Module.Controllers {
    [ApiController]
    [Route("[controller]")]
    public class EnergyController(ILogger<EnergyController> logger, EnergyConsumptionContext context) : ControllerBase {

        [HttpPost]
        public async Task<IActionResult> SubmitEntries([FromBody] IEnumerable<EnergyConsumptionPointInTime> entries, CancellationToken cancellationToken = default) {
            if (entries.Count() > 150) {
                return BadRequest();
            }

            try {
                await UpsertEntries(entries, cancellationToken);

                return Ok();
            } catch (Exception ex) {
                logger.LogError(ex, "Unexpected error when adding entries");
                return StatusCode(StatusCodes.Status500InternalServerError, "Unexpected error");
            }
        }

        private async Task UpsertEntries(IEnumerable<EnergyConsumptionPointInTime> entries, CancellationToken cancellationToken) {
            List<EnergyConsumptionPointInTime> alreadyInserted = [];
            foreach (var newEntry in entries) {
                if (newEntry.To >= DateTime.UtcNow.AddHours(-1)) {
                    logger.LogInformation("{Module} - Entry '{From}' '{To}' '{Source}' is in the future, skipping", nameof(EnergyConsumptionModule), newEntry.From, newEntry.To, newEntry.Source);
                    continue;
                }

                var entry = await context.EnergyConsumption.FirstOrDefaultAsync((x) => x.From == newEntry.From && x.To == newEntry.To && x.Source == newEntry.Source, cancellationToken);
                if (entry is not null) {
                    logger.LogInformation("{Module} - Entry '{From}' '{To}' '{Source}' already existing, skipping", nameof(EnergyConsumptionModule), newEntry.From, newEntry.To, newEntry.Source);
                    continue;
                }

                if (alreadyInserted.Any((x) => x.From == newEntry.From && x.To == newEntry.To && x.Source == newEntry.Source)) {
                    logger.LogInformation("{Module} - Entry '{From}' '{To}' '{Source}' is a duplicate, skipping", nameof(EnergyConsumptionModule), newEntry.From, newEntry.To, newEntry.Source);
                    continue;
                }

                logger.LogInformation("{Module} - Entry '{From}' '{To}' '{Source}' not already existing, adding", nameof(EnergyConsumptionModule), newEntry.From, newEntry.To, newEntry.Source);
                await context.EnergyConsumption.AddAsync(newEntry, cancellationToken);
                alreadyInserted.Add(newEntry);
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
