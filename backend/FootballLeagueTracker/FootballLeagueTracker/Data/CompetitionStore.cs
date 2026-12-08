using System.Globalization;
using FootballLeagueTracker.DTOs;
using FootballLeagueTracker.Models;

namespace FootballLeagueTracker.Data;

public sealed class CompetitionStore(string path)
{
    public void Initialize(bool seedDemo)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var db = Open();
        db.Execute("PRAGMA journal_mode = WAL");
        db.Execute("BEGIN IMMEDIATE");
        try
        {
            var version = db.Query("PRAGMA user_version", row => row.Int(0)).Single();
            if (version > 1) throw new InvalidOperationException("Database schema is newer than this app.");
            if (version == 0)
            {
                db.Execute("""
                    CREATE TABLE Leagues (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL COLLATE NOCASE UNIQUE
                    )
                    """);
                db.Execute("""
                    CREATE TABLE Seasons (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        LeagueId INTEGER NOT NULL REFERENCES Leagues(Id) ON DELETE RESTRICT,
                        Name TEXT NOT NULL COLLATE NOCASE,
                        UNIQUE (LeagueId, Name)
                    )
                    """);
                db.Execute("""
                    CREATE TABLE Teams (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        SeasonId INTEGER NOT NULL REFERENCES Seasons(Id) ON DELETE RESTRICT,
                        Name TEXT NOT NULL COLLATE NOCASE,
                        UNIQUE (SeasonId, Name),
                        UNIQUE (SeasonId, Id)
                    )
                    """);
                db.Execute("""
                    CREATE TABLE Matches (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        SeasonId INTEGER NOT NULL REFERENCES Seasons(Id) ON DELETE RESTRICT,
                        HomeTeamId INTEGER NOT NULL,
                        AwayTeamId INTEGER NOT NULL,
                        Kickoff TEXT NOT NULL,
                        HomeGoals INTEGER,
                        AwayGoals INTEGER,
                        CHECK (HomeTeamId <> AwayTeamId),
                        CHECK ((HomeGoals IS NULL AND AwayGoals IS NULL) OR
                            (HomeGoals IS NOT NULL AND AwayGoals IS NOT NULL
                             AND HomeGoals BETWEEN 0 AND 99 AND AwayGoals BETWEEN 0 AND 99)),
                        FOREIGN KEY (SeasonId, HomeTeamId) REFERENCES Teams(SeasonId, Id),
                        FOREIGN KEY (SeasonId, AwayTeamId) REFERENCES Teams(SeasonId, Id),
                        UNIQUE (SeasonId, HomeTeamId, AwayTeamId, Kickoff)
                    )
                    """);
                if (seedDemo)
                {
                    db.Execute("INSERT INTO Leagues (Name) VALUES ('Premier League'), ('La Liga'), ('Serie A')");
                    db.Execute("INSERT INTO Seasons (LeagueId, Name) VALUES (1, '2026/27')");
                    db.Execute("""
                        INSERT INTO Teams (SeasonId, Name)
                        VALUES (1, 'Arsenal'), (1, 'Liverpool'), (1, 'Manchester City'), (1, 'Chelsea')
                        """);
                    db.Execute("""
                        INSERT INTO Matches (SeasonId, HomeTeamId, AwayTeamId, Kickoff, HomeGoals, AwayGoals)
                        VALUES (1, 1, 2, '2026-11-21T15:00:00.0000000+00:00', 2, 1),
                               (1, 3, 4, '2026-11-22T16:30:00.0000000+00:00', 1, 1),
                               (1, 2, 3, '2026-12-12T15:00:00.0000000+00:00', NULL, NULL)
                        """);
                }
                db.Execute("PRAGMA user_version = 1");
            }
            db.Execute("COMMIT");
        }
        catch
        {
            db.Execute("ROLLBACK");
            throw;
        }
    }

    public List<League> Leagues()
    {
        using var db = Open();
        return db.Query("SELECT Id, Name FROM Leagues ORDER BY Id DESC", ReadLeague);
    }

    public League? League(int id)
    {
        using var db = Open();
        return db.Query("SELECT Id, Name FROM Leagues WHERE Id = ?1", ReadLeague, id).SingleOrDefault();
    }

    public League CreateLeague(string name)
    {
        using var db = Open();
        db.Execute("INSERT INTO Leagues (Name) VALUES (?1)", name);
        return new League { Id = db.LastId, Name = name };
    }

    public bool UpdateLeague(int id, string name)
    {
        using var db = Open();
        db.Execute("UPDATE Leagues SET Name = ?1 WHERE Id = ?2", name, id);
        return db.Changes > 0;
    }

    public bool DeleteLeague(int id)
    {
        using var db = Open();
        db.Execute("DELETE FROM Leagues WHERE Id = ?1", id);
        return db.Changes > 0;
    }

    public List<SeasonDto> Seasons(int leagueId)
    {
        using var db = Open();
        return db.Query("SELECT Id, LeagueId, Name FROM Seasons WHERE LeagueId = ?1 ORDER BY Id DESC",
            ReadSeason, leagueId);
    }

    public SeasonDto? Season(int id)
    {
        using var db = Open();
        return db.Query("SELECT Id, LeagueId, Name FROM Seasons WHERE Id = ?1", ReadSeason, id).SingleOrDefault();
    }

    public SeasonDto CreateSeason(int leagueId, string name)
    {
        using var db = Open();
        db.Execute("INSERT INTO Seasons (LeagueId, Name) VALUES (?1, ?2)", leagueId, name);
        return new SeasonDto(db.LastId, leagueId, name);
    }

    public List<TeamDto> Teams(int seasonId)
    {
        using var db = Open();
        return db.Query("SELECT Id, Name FROM Teams WHERE SeasonId = ?1 ORDER BY Name, Id",
            row => new TeamDto(row.Int(0), row.Text(1)), seasonId);
    }

    public TeamDto RegisterTeam(int seasonId, string name)
    {
        using var db = Open();
        db.Execute("INSERT INTO Teams (SeasonId, Name) VALUES (?1, ?2)", seasonId, name);
        return new TeamDto(db.LastId, name);
    }

    public List<MatchDto> Matches(int seasonId)
    {
        using var db = Open();
        return db.Query("""
            SELECT m.Id, h.Id, h.Name, a.Id, a.Name, m.Kickoff, m.HomeGoals, m.AwayGoals
            FROM Matches m JOIN Teams h ON h.Id = m.HomeTeamId JOIN Teams a ON a.Id = m.AwayTeamId
            WHERE m.SeasonId = ?1 ORDER BY m.Kickoff, m.Id
            """, row => new MatchDto(row.Int(0), row.Int(1), row.Text(2), row.Int(3), row.Text(4),
                row.Text(5), row.NullableInt(6), row.NullableInt(7)), seasonId);
    }

    public int CreateMatch(int seasonId, MatchRequest request)
    {
        using var db = Open();
        db.Execute("INSERT INTO Matches (SeasonId, HomeTeamId, AwayTeamId, Kickoff) VALUES (?1, ?2, ?3, ?4)",
            seasonId, request.HomeTeamId, request.AwayTeamId,
            request.Kickoff!.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        return db.LastId;
    }

    public bool SetScore(int seasonId, int matchId, ScoreRequest request)
    {
        using var db = Open();
        db.Execute("UPDATE Matches SET HomeGoals = ?1, AwayGoals = ?2 WHERE Id = ?3 AND SeasonId = ?4",
            request.HomeGoals, request.AwayGoals, matchId, seasonId);
        return db.Changes > 0;
    }

    public IReadOnlyList<StandingDto> Standings(int seasonId)
    {
        using var db = Open();
        var rows = db.Query("""
            WITH Results AS (
                SELECT HomeTeamId AS TeamId, HomeGoals AS GoalsFor, AwayGoals AS GoalsAgainst
                FROM Matches WHERE SeasonId = ?1 AND HomeGoals IS NOT NULL
                UNION ALL
                SELECT AwayTeamId, AwayGoals, HomeGoals
                FROM Matches WHERE SeasonId = ?1 AND AwayGoals IS NOT NULL
            )
            SELECT t.Id, t.Name, COUNT(r.TeamId),
                   SUM(CASE WHEN r.GoalsFor > r.GoalsAgainst THEN 1 ELSE 0 END),
                   SUM(CASE WHEN r.GoalsFor = r.GoalsAgainst THEN 1 ELSE 0 END),
                   SUM(CASE WHEN r.GoalsFor < r.GoalsAgainst THEN 1 ELSE 0 END),
                   COALESCE(SUM(r.GoalsFor), 0), COALESCE(SUM(r.GoalsAgainst), 0)
            FROM Teams t LEFT JOIN Results r ON r.TeamId = t.Id
            WHERE t.SeasonId = ?1 GROUP BY t.Id, t.Name
            """, row => new StandingDto(row.Int(0), row.Text(1), row.Int(2), row.Int(3),
                row.Int(4), row.Int(5), row.Int(6), row.Int(7)), seasonId);

        return rows.OrderByDescending(team => team.Points)
            .ThenByDescending(team => team.GoalDifference)
            .ThenByDescending(team => team.GoalsFor)
            .ThenBy(team => team.Team, StringComparer.OrdinalIgnoreCase)
            .ThenBy(team => team.TeamId)
            .ToArray();
    }

    private SqliteDatabase Open() => new(path);
    private static League ReadLeague(SqliteDatabase.Row row) => new() { Id = row.Int(0), Name = row.Text(1) };
    private static SeasonDto ReadSeason(SqliteDatabase.Row row) => new(row.Int(0), row.Int(1), row.Text(2));
}
