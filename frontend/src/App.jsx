import { useEffect, useState } from 'react'
import './App.css'

const emptySeason = { teams: [], matches: [], standings: [] }
const navigation = [
  ['standings', 'Bảng xếp hạng', '▤'],
  ['matches', 'Lịch & kết quả', '◷'],
  ['manage', 'Quản lý mùa giải', '⚙'],
]

async function api(path, { method = 'GET', body, signal } = {}) {
  const response = await fetch('/api' + path, {
    method,
    signal,
    headers: body ? { 'Content-Type': 'application/json' } : undefined,
    body: body ? JSON.stringify(body) : undefined,
  })
  if (!response.ok) {
    const error = await response.json().catch(() => ({}))
    throw new Error(error.message || Object.values(error.errors || {}).flat()[0] || 'Yêu cầu thất bại (' + response.status + ').')
  }
  return response.status === 204 ? null : response.json()
}

const formatDate = new Intl.DateTimeFormat('vi-VN', { dateStyle: 'medium', timeStyle: 'short' })

function App() {
  const [leagues, setLeagues] = useState([])
  const [seasons, setSeasons] = useState([])
  const [leagueId, setLeagueId] = useState('')
  const [seasonId, setSeasonId] = useState('')
  const [detail, setDetail] = useState(emptySeason)
  const [tab, setTab] = useState('standings')
  const [revision, setRevision] = useState(0)
  const [pending, setPending] = useState(false)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    api('/leagues', { signal: controller.signal }).then((items) => {
      setLeagues(items)
      setLeagueId((current) => items.some((item) => item.id === current) ? current : (items.at(-1)?.id ?? ''))
    }).catch((requestError) => {
      if (!controller.signal.aborted) setError(requestError.message)
    }).finally(() => {
      if (!controller.signal.aborted) setLoading(false)
    })
    return () => controller.abort()
  }, [revision])

  useEffect(() => {
    if (!leagueId) return
    const controller = new AbortController()
    api('/leagues/' + leagueId + '/seasons', { signal: controller.signal }).then((items) => {
      setSeasons(items)
      setSeasonId((current) => items.some((item) => item.id === current) ? current : (items[0]?.id ?? ''))
    }).catch((requestError) => {
      if (!controller.signal.aborted) setError(requestError.message)
    })
    return () => controller.abort()
  }, [leagueId, revision])

  useEffect(() => {
    if (!seasonId) return
    const controller = new AbortController()
    const base = '/seasons/' + seasonId
    const options = { signal: controller.signal }
    Promise.all([api(base + '/teams', options), api(base + '/matches', options), api(base + '/standings', options)])
      .then(([teams, matches, standings]) => setDetail({ teams, matches, standings }))
      .catch((requestError) => {
        if (!controller.signal.aborted) setError(requestError.message)
      })
    return () => controller.abort()
  }, [seasonId, revision])

  const league = leagues.find((item) => item.id === leagueId)
  const season = seasons.find((item) => item.id === seasonId)
  const teams = season ? detail.teams : []
  const matches = season ? detail.matches : []
  const standings = season ? detail.standings : []
  const played = matches.filter((match) => match.homeGoals !== null).length
  const base = '/seasons/' + seasonId

  function chooseLeague(id) {
    setLeagueId(id)
    setSeasons([])
    setSeasonId('')
    setDetail(emptySeason)
  }

  function chooseSeason(id) {
    setSeasonId(id)
    setDetail(emptySeason)
  }

  async function mutate(path, method, body, onSuccess) {
    setPending(true)
    setError('')
    try {
      const result = await api(path, { method, body })
      onSuccess?.(result)
      setRevision((value) => value + 1)
    } catch (requestError) {
      setError(requestError.message)
    } finally {
      setPending(false)
    }
  }

  function submitName(event, path, method = 'POST', afterSave) {
    event.preventDefault()
    const form = event.currentTarget
    const name = new FormData(form).get('name').trim()
    mutate(path, method, { name }, (result) => {
      if (method === 'POST') form.reset()
      afterSave?.(result)
    })
  }

  function submitMatch(event) {
    event.preventDefault()
    const form = event.currentTarget
    const values = new FormData(form)
    mutate(base + '/matches', 'POST', {
      homeTeamId: Number(values.get('homeTeamId')),
      awayTeamId: Number(values.get('awayTeamId')),
      kickoff: new Date(values.get('kickoff')).toISOString(),
    }, () => form.reset())
  }

  function submitScore(event, matchId) {
    event.preventDefault()
    const values = new FormData(event.currentTarget)
    mutate(base + '/matches/' + matchId + '/score', 'PUT', {
      homeGoals: Number(values.get('homeGoals')),
      awayGoals: Number(values.get('awayGoals')),
    })
  }

  return (
    <div className="workspace">
      <aside className="sidebar">
        <div className="brand"><span className="brand-mark" aria-hidden="true">FT</span><div>Football League<span>Tracker</span></div></div>
        <nav aria-label="Điều hướng chính">
          {navigation.map(([id, label, symbol]) => (
            <button type="button" key={id} aria-current={tab === id ? 'page' : undefined} onClick={() => setTab(id)}>
              <span aria-hidden="true">{symbol}</span>{label}
            </button>
          ))}
        </nav>
      </aside>
      <main className="dashboard">
        <header className="page-header">
          <div><h1>{navigation.find(([id]) => id === tab)[1]}</h1><p>{league?.name || 'Football League Tracker'}{season ? ' · ' + season.name : ''}</p></div>
          <div className="filters">
            <label>Giải đấu<select value={leagueId} disabled={!leagues.length || pending} onChange={(event) => chooseLeague(Number(event.target.value))}>
              {!leagues.length && <option value="">Chưa có giải đấu</option>}
              {leagues.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
            </select></label>
            <label>Mùa giải<select value={seasonId} disabled={!seasons.length || pending} onChange={(event) => chooseSeason(Number(event.target.value))}>
              {!seasons.length && <option value="">Chưa có mùa giải</option>}
              {seasons.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
            </select></label>
          </div>
        </header>
        {error && <div className="error" role="alert">{error} <button type="button" onClick={() => setError('')} aria-label="Đóng thông báo">×</button></div>}
        {loading && <p role="status">Đang tải giải đấu…</p>}

        {tab === 'standings' && season && <>
          <div className="stats">
            <Stat label="Đội tham dự" value={teams.length} />
            <Stat label="Trận đã lên lịch" value={matches.length} />
            <Stat label="Trận đã có kết quả" value={played} />
          </div>
          <section className="panel">
            <div className="panel-heading"><h2>Thứ hạng</h2><p>Thắng 3 điểm · Hòa 1 điểm</p></div>
            {standings.length ? <Standings rows={standings} /> : <p className="empty">Hãy đăng ký đội bóng để bắt đầu mùa giải.</p>}
          </section>
        </>}

        {tab === 'matches' && season && <>
          <section className="panel">
            <div className="panel-heading"><h2>Lên lịch trận đấu</h2></div>
            {teams.length < 2 ? <p className="empty">Cần đăng ký ít nhất hai đội bóng.</p> :
              <form className="form-row match-form" onSubmit={submitMatch} key={seasonId}>
                <TeamSelect name="homeTeamId" label="Đội nhà" teams={teams} />
                <TeamSelect name="awayTeamId" label="Đội khách" teams={teams} />
                <label>Giờ thi đấu<input type="datetime-local" name="kickoff" required /></label>
                <button className="primary" disabled={pending}>Tạo trận</button>
              </form>}
          </section>
          <section className="panel">
            <div className="panel-heading"><h2>Các trận đấu</h2></div>
            {matches.length === 0 && <p className="empty">Mùa giải chưa có trận nào.</p>}
            {matches.map((match) => (
              <article className="match" key={match.id + ':' + match.homeGoals + ':' + match.awayGoals}>
                <div><strong>{match.homeTeam} – {match.awayTeam}</strong><p>{formatDate.format(new Date(match.kickoff))}</p></div>
                <form className="score-form" onSubmit={(event) => submitScore(event, match.id)}>
                  <input aria-label={'Bàn thắng của ' + match.homeTeam} type="number" min="0" max="99" name="homeGoals" defaultValue={match.homeGoals ?? ''} required />
                  <span aria-hidden="true">:</span>
                  <input aria-label={'Bàn thắng của ' + match.awayTeam} type="number" min="0" max="99" name="awayGoals" defaultValue={match.awayGoals ?? ''} required />
                  <button disabled={pending}>Lưu tỉ số</button>
                </form>
              </article>
            ))}
          </section>
        </>}

        {tab !== 'manage' && !loading && !season && <section className="panel">
          <p className="empty">Hãy tạo hoặc chọn một mùa giải để xem dữ liệu.</p>
          <button className="empty-action" type="button" onClick={() => setTab('manage')}>Quản lý mùa giải</button>
        </section>}

        {tab === 'manage' && <div className="manage-grid">
          <section className="panel">
            <div className="panel-heading"><h2>Giải đấu</h2></div>
            <NameForm label="Thêm giải đấu" placeholder="Ví dụ V.League 1" pending={pending}
              onSubmit={(event) => submitName(event, '/leagues', 'POST', (item) => chooseLeague(item.id))} />
            {league && <>
              <NameForm key={leagueId} label="Đổi tên giải đang chọn" value={league.name} button="Lưu" pending={pending}
                onSubmit={(event) => submitName(event, '/leagues/' + leagueId, 'PUT')} />
              <div className="form-row"><button className="danger" type="button" disabled={pending} onClick={() => {
                if (window.confirm('Xóa giải đấu ' + league.name + '?')) {
                  mutate('/leagues/' + leagueId, 'DELETE', null, () => chooseLeague(''))
                }
              }}>Xóa giải đang chọn</button></div>
            </>}
          </section>
          {league && <section className="panel">
            <div className="panel-heading"><h2>Mùa giải</h2></div>
            <NameForm label="Tên mùa giải" placeholder="Ví dụ 2026/27" pending={pending}
              onSubmit={(event) => submitName(event, '/leagues/' + leagueId + '/seasons', 'POST', (item) => chooseSeason(item.id))} />
          </section>}
          {season && <section className="panel teams-panel">
            <div className="panel-heading"><h2>Đội tham dự</h2></div>
            <NameForm label="Tên đội bóng" placeholder="Ví dụ Hà Nội FC" pending={pending}
              onSubmit={(event) => submitName(event, base + '/teams')} />
            {teams.length > 0 && <ul className="team-list">{teams.map((team) => <li key={team.id}>{team.name}</li>)}</ul>}
          </section>}
        </div>}
      </main>
    </div>
  )
}

function Stat({ label, value }) {
  return <div className="stat"><span>{label}</span><strong>{value}</strong></div>
}

function Standings({ rows }) {
  const columns = [
    ['played', 'Tr', 'Trận'], ['won', 'T', 'Thắng'], ['drawn', 'H', 'Hòa'], ['lost', 'B', 'Bại'],
    ['goalsFor', 'BT', 'Bàn thắng'], ['goalsAgainst', 'BB', 'Bàn bại'], ['goalDifference', 'HS', 'Hiệu số'],
    ['points', 'Đ', 'Điểm'],
  ]
  return <div className="table-scroll"><table>
    <thead><tr><th scope="col">Hạng</th><th scope="col">Đội bóng</th>
      {columns.map(([key, short, label]) => <th key={key} scope="col"><abbr title={label}>{short}</abbr></th>)}
    </tr></thead>
    <tbody>{rows.map((team, index) => <tr key={team.teamId}>
      <td><span className={index === 0 ? 'rank first' : 'rank'}>{index + 1}</span></td>
      <th scope="row">{team.team}</th>
      {columns.map(([key]) => <td key={key} className={key === 'points' ? 'points' : undefined}>{team[key]}</td>)}
    </tr>)}</tbody>
  </table></div>
}

function TeamSelect({ name, label, teams }) {
  return <label>{label}<select name={name} defaultValue="" required>
    <option value="" disabled>Chọn đội</option>
    {teams.map((team) => <option key={team.id} value={team.id}>{team.name}</option>)}
  </select></label>
}

function NameForm({ label, value, placeholder, button = 'Thêm', onSubmit, pending }) {
  return <form className="form-row" onSubmit={onSubmit}>
    <label>{label}<input name="name" placeholder={placeholder} defaultValue={value} maxLength={100} required /></label>
    <button className="primary" disabled={pending}>{button}</button>
  </form>
}

export default App
