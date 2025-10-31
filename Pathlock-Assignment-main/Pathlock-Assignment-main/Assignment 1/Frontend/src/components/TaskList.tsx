import type { TaskItem } from '../types';
import TaskItemCmp from './TaskItem';

interface Props {
  tasks: TaskItem[];
  onToggle: (id: string) => Promise<void>;
  onDelete: (id: string) => Promise<void>;
}

export default function TaskList({ tasks, onToggle, onDelete }: Props) {
  if (!tasks.length) return <div className="empty">No tasks yet. Add your first task!</div>;
  return (
    <div className="list">
      {tasks.map((t) => (
        <TaskItemCmp key={t.id} task={t} onToggle={onToggle} onDelete={onDelete} />
      ))}
    </div>
  );
}
