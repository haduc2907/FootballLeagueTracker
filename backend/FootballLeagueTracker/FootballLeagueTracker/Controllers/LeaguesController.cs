using FootballLeagueTracker.Data;
using FootballLeagueTracker.DTOs;
using FootballLeagueTracker.Models;
using Microsoft.AspNetCore.Mvc;

namespace FootballLeagueTracker.Controllers;

[ApiController]
[Route("api/leagues")]
public sealed class LeaguesController(CompetitionStore store) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll([FromQuery] string? keyword)
    {
        var leagues = store.Leagues().AsEnumerable();
        var term = keyword?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            leagues = leagues.Where(league => league.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return Ok(leagues.Select(ToDto).ToArray());
    }

    [HttpGet("{id:int}")]
    public IActionResult GetLeague(int id)
    {
        var league = store.League(id);
        return league is null ? NotFound() : Ok(ToDto(league));
    }

    [HttpPost]
    public IActionResult Create(NameRequest request)
    {
        try
        {
            var league = store.CreateLeague(request.Name.Trim());
            return CreatedAtAction(nameof(GetLeague), new { id = league.Id }, ToDto(league));
        }
        catch (SqliteException exception) when (exception.IsConstraint)
        {
            return Conflict(new { message = "Tên giải đấu đã tồn tại." });
        }
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, NameRequest request)
    {
        try
        {
            return store.UpdateLeague(id, request.Name.Trim()) ? NoContent() : NotFound();
        }
        catch (SqliteException exception) when (exception.IsConstraint)
        {
            return Conflict(new { message = "Tên giải đấu đã tồn tại." });
        }
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        try
        {
            return store.DeleteLeague(id) ? NoContent() : NotFound();
        }
        catch (SqliteException exception) when (exception.IsConstraint)
        {
            return Conflict(new { message = "Giải đấu đã có mùa giải nên không thể xóa." });
        }
    }

    [HttpGet("{id:int}/seasons")]
    public IActionResult GetSeasons(int id) =>
        store.League(id) is null ? NotFound() : Ok(store.Seasons(id));

    [HttpPost("{id:int}/seasons")]
    public IActionResult CreateSeason(int id, NameRequest request)
    {
        if (store.League(id) is null) return NotFound();
        try
        {
            var season = store.CreateSeason(id, request.Name.Trim());
            return CreatedAtAction(nameof(SeasonsController.GetSeason), "Seasons", new { id = season.Id }, season);
        }
        catch (SqliteException exception) when (exception.IsConstraint)
        {
            return Conflict(new { message = "Tên mùa giải đã tồn tại hoặc giải đấu vừa bị xóa." });
        }
    }

    private static LeagueDto ToDto(League league) => new() { Id = league.Id, Name = league.Name };
}
