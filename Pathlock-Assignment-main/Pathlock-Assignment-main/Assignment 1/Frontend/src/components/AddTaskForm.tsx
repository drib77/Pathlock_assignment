import { useState } from 'react';

interface Props {
  onAdd: (description: string) => Promise<void>;
}

export default function AddTaskForm({ onAdd }: Props) {
  const [description, setDescription] = useState('');
  const [submitting, setSubmitting] = useState(false);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    const trimmed = description.trim();
    if (!trimmed) return;
    setSubmitting(true);
    try {
      await onAdd(trimmed);
      setDescription('');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <form onSubmit={handleSubmit} className="row">
      <input
        className="input"
        placeholder="Add a new task..."
        value={description}
        onChange={(e) => setDescription(e.target.value)}
        disabled={submitting}
      />
      <button className="button primary" disabled={submitting || !description.trim()}>
        {submitting ? 'Adding...' : 'Add'}
      </button>
    </form>
  );
}
