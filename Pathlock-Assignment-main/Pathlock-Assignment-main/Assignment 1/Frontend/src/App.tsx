import { useEffect, useState } from 'react';
import './styles.css';
import AddTaskForm from './components/AddTaskForm';
import TaskList from './components/TaskList';
import type { TaskItem } from './types';
import { fetchTasks, addTask, toggleTask, deleteTask } from './api';

export default function App() {
  const [tasks, setTasks] = useState<TaskItem[]>([]);
  const [loading, setLoading] = useState(true);

  async function load() {
    setLoading(true);
    try {
      const data = await fetchTasks();
      setTasks(data);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function handleAdd(description: string) {
    const created = await addTask(description);
    setTasks((prev) => [...prev, created]);
  }

  async function handleToggle(id: string) {
    const updated = await toggleTask(id);
    setTasks((prev) => prev.map((t) => (t.id === id ? updated : t)));
  }

  async function handleDelete(id: string) {
    await deleteTask(id);
    setTasks((prev) => prev.filter((t) => t.id !== id));
  }

  return (
    <div className="container">
      <div className="card">
        <div className="header">
          <div>
            <h1 className="title">Task Manager</h1>
            <p className="subtitle">Minimal full-stack demo (.NET 8 + React + TS)</p>
          </div>
          <button className="button" onClick={load} disabled={loading}>
            {loading ? 'Loading…' : 'Refresh'}
          </button>
        </div>
        <AddTaskForm onAdd={handleAdd} />
        <div style={{ height: 12 }} />
        {loading ? <div className="empty">Loading tasks…</div> : <TaskList tasks={tasks} onToggle={handleToggle} onDelete={handleDelete} />}
      </div>
    </div>
  );
}
