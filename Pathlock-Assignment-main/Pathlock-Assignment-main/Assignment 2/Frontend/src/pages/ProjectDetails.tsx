import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import api from '../api';

 type Task = { id: string; title: string; dueDateUtc?: string; completed: boolean; projectId: string };

export default function ProjectDetails() {
  const { id } = useParams();
  const projectId = id!;
  const [tasks, setTasks] = useState<Task[]>([]);
  const [title, setTitle] = useState('');
  const [due, setDue] = useState<string>('');

  async function load() {
    const { data } = await api.get<Task[]>(`/projects/${projectId}/tasks`);
    setTasks(data);
  }

  useEffect(() => { load(); }, [projectId]);

  async function addTask(e: React.FormEvent) {
    e.preventDefault();
    const dueDateUtc = due ? new Date(due).toISOString() : null;
    await api.post(`/projects/${projectId}/tasks`, { title, dueDateUtc });
    setTitle(''); setDue('');
    await load();
  }

  async function toggle(t: Task) {
    await api.put(`/projects/${projectId}/tasks/${t.id}`, { title: t.title, dueDateUtc: t.dueDateUtc, completed: !t.completed });
    await load();
  }

  async function removeTask(taskId: string) {
    await api.delete(`/projects/${projectId}/tasks/${taskId}`);
    await load();
  }

  async function schedule() {
    await api.post(`/projects/${projectId}/schedule`);
    await load();
  }

  return (
    <div style={{ maxWidth: 800, margin: '30px auto' }}>
      <div style={{ display:'flex', justifyContent:'space-between', alignItems:'center' }}>
        <h2>Project Tasks</h2>
        <Link to="/">Back</Link>
      </div>

      <button onClick={schedule}>Smart Schedule</button>

      <h3>Add Task</h3>
      <form onSubmit={addTask}>
        <input placeholder="Title" value={title} onChange={(e)=>setTitle(e.target.value)} required />
        <input type="date" value={due} onChange={(e)=>setDue(e.target.value)} />
        <button>Add</button>
      </form>

      <ul>
        {tasks.map(t => (
          <li key={t.id}>
            <input type="checkbox" checked={t.completed} onChange={()=>toggle(t)} />
            <span style={{ textDecoration: t.completed ? 'line-through' : 'none', marginLeft: 8 }}>{t.title}</span>
            {t.dueDateUtc && <small style={{ marginLeft: 8 }}>Due {new Date(t.dueDateUtc).toLocaleDateString()}</small>}
            <button onClick={()=>removeTask(t.id)} style={{ marginLeft: 12 }}>Delete</button>
          </li>
        ))}
      </ul>
    </div>
  );
}
