using FootballLeagueTracker.Data;
using FootballLeagueTracker.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace FootballLeagueTracker.Controllers;

[ApiController]
[Route("api/seasons")]
public sealed class SeasonsController(CompetitionStore store) : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult GetSeason(int id)
    {
        var season = store.Season(id);
        return season is null ? NotFound() : Ok(season);
    }

    [HttpGet("{id:int}/teams")]
    public IActionResult GetTeams(int id) =>
        store.Season(id) is null ? NotFound() : Ok(store.Teams(id));

    [HttpPost("{id:int}/teams")]
    public IActionResult RegisterTeam(int id, NameRequest request)
    {
        if (store.Season(id) is null) return NotFound();
        try
        {
            var team = store.RegisterTeam(id, request.Name.Trim());
            return CreatedAtAction(nameof(GetTeam), new { id, teamId = team.Id }, team);
        }
        catch (SqliteException exception) when (exception.IsConstraint)
        {
            return Conflict(new { message = "Đội bóng đã có trong mùa giải." });
        }
    }

    [HttpGet("{id:int}/teams/{teamId:int}")]
    public IActionResult GetTeam(int id, int teamId)
    {
        var team = store.Teams(id).SingleOrDefault(team => team.Id == teamId);
        return team is null ? NotFound() : Ok(team);
    }

    [HttpGet("{id:int}/matches")]
    public IActionResult GetMatches(int id) =>
        store.Season(id) is null ? NotFound() : Ok(store.Matches(id));

    [HttpGet("{id:int}/matches/{matchId:int}")]
    public IActionResult GetMatch(int id, int matchId)
    {
        var match = store.Matches(id).SingleOrDefault(match => match.Id == matchId);
        return match is null ? NotFound() : Ok(match);
    }

    [HttpPost("{id:int}/matches")]
    public IActionResult CreateMatch(int id, MatchRequest request)
    {
        if (store.Season(id) is null) return NotFound();
        if (request.HomeTeamId == request.AwayTeamId)
            return BadRequest(new { message = "Hai đội thi đấu phải khác nhau." });

        var teams = store.Teams(id);
        if (!teams.Any(team => team.Id == request.HomeTeamId) || !teams.Any(team => team.Id == request.AwayTeamId))
            return BadRequest(new { message = "Cả hai đội phải thuộc mùa giải này." });

        try
        {
            var matchId = store.CreateMatch(id, request);
            return CreatedAtAction(nameof(GetMatch), new { id, matchId }, new { id = matchId });
        }
        catch (SqliteException exception) when (exception.IsConstraint)
        {
            return Conflict(new { message = "Trận đấu này đã tồn tại." });
        }
    }

    [HttpPut("{id:int}/matches/{matchId:int}/score")]
    public IActionResult SetScore(int id, int matchId, ScoreRequest request) =>
        store.SetScore(id, matchId, request) ? NoContent() : NotFound();

    [HttpGet("{id:int}/standings")]
    public IActionResult GetStandings(int id) =>
        store.Season(id) is null ? NotFound() : Ok(store.Standings(id));
}
