import type { TaskItem as Task } from '../types';

interface Props {
  task: Task;
  onToggle: (id: string) => Promise<void>;
  onDelete: (id: string) => Promise<void>;
}

export default function TaskItem({ task, onToggle, onDelete }: Props) {
  const created = new Date(task.createdAtUtc).toLocaleString();
  return (
    <div className="item">
      <div className="item-left">
        <input
          className="checkbox"
          type="checkbox"
          checked={task.isCompleted}
          onChange={() => onToggle(task.id)}
        />
        <div>
          <p className={`desc ${task.isCompleted ? 'completed' : ''}`}>{task.description}</p>
          <div className="time">Created: {created}</div>
        </div>
      </div>
      <div className="row">
        <button className="button success" onClick={() => onToggle(task.id)}>
          {task.isCompleted ? 'Undo' : 'Done'}
        </button>
        <button className="button danger" onClick={() => onDelete(task.id)}>Delete</button>
      </div>
    </div>
  );
}
