using System.ComponentModel.DataAnnotations;

namespace FootballLeagueTracker.DTOs;

public sealed record NameRequest([Required, StringLength(100), RegularExpression(@"^[^\u0000]+$")] string Name);
public sealed record SeasonDto(int Id, int LeagueId, string Name);
public sealed record TeamDto(int Id, string Name);
public sealed record MatchRequest([Range(1, int.MaxValue)] int HomeTeamId,
    [Range(1, int.MaxValue)] int AwayTeamId, [Required] DateTimeOffset? Kickoff);
public sealed record ScoreRequest([Required, Range(0, 99)] int? HomeGoals, [Required, Range(0, 99)] int? AwayGoals);
public sealed record MatchDto(int Id, int HomeTeamId, string HomeTeam, int AwayTeamId, string AwayTeam,
    string Kickoff, int? HomeGoals, int? AwayGoals);
public sealed record StandingDto(int TeamId, string Team, int Played, int Won, int Drawn, int Lost,
    int GoalsFor, int GoalsAgainst)
{
    public int GoalDifference => GoalsFor - GoalsAgainst;
    public int Points => Won * 3 + Drawn;
}
