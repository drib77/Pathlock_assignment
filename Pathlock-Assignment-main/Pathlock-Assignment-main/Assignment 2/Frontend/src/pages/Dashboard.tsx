import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import api from '../api';
import { useAuth } from '../auth';

type Project = { id: string; title: string; description?: string; createdAtUtc: string };

export default function Dashboard() {
  const { username, logout } = useAuth();
  const [projects, setProjects] = useState<Project[]>([]);
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [error, setError] = useState<string | null>(null);

  async function load() {
    const { data } = await api.get<Project[]>("/projects/");
    setProjects(data);
  }

  useEffect(() => { load(); }, []);

  async function createProject(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await api.post("/projects/", { title, description });
      setTitle(''); setDescription('');
      await load();
    } catch (e: any) {
      setError(e?.response?.data?.message || 'Failed to create project');
    }
  }

  async function deleteProject(id: string) {
    await api.delete(`/projects/${id}`);
    await load();
  }

  return (
    <div style={{ maxWidth: 800, margin: '30px auto' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <h2>Welcome, {username}</h2>
        <button onClick={logout}>Logout</button>
      </div>

      <h3>Create Project</h3>
      <form onSubmit={createProject}>
        <input placeholder="Title" value={title} onChange={(e)=>setTitle(e.target.value)} required minLength={3} maxLength={100} />
        <input placeholder="Description (optional)" value={description} onChange={(e)=>setDescription(e.target.value)} maxLength={500} />
        <button>Create</button>
      </form>
      {error && <div style={{ color:'red' }}>{error}</div>}

      <h3>Your Projects</h3>
      <ul>
        {projects.map(p => (
          <li key={p.id}>
            <Link to={`/projects/${p.id}`}>{p.title}</Link>
            <small style={{ marginLeft: 8, color: '#666' }}>Created {new Date(p.createdAtUtc).toLocaleString()}</small>
            <button onClick={()=>deleteProject(p.id)} style={{ marginLeft: 12 }}>Delete</button>
          </li>
        ))}
      </ul>
    </div>
  );
}
