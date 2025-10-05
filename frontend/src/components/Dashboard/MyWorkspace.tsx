import { useNavigate } from 'react-router-dom';
import './MyWorkspace.css';

interface WorkspaceCard {
  title: string;
  count: number;
  icon: string;
  color: string;
  filter: string;
}

const MyWorkspace = () => {
  const navigate = useNavigate();

  const cards: WorkspaceCard[] = [
    {
      title: 'Due Today',
      count: 8,
      icon: '🔴',
      color: '#ef4444',
      filter: 'due-today',
    },
    {
      title: 'Due Within 3 Days',
      count: 15,
      icon: '🟡',
      color: '#f59e0b',
      filter: 'due-soon',
    },
    {
      title: 'Resubmit Required',
      count: 12,
      icon: '📄',
      color: '#ef4444',
      filter: 'resubmit',
    },
    {
      title: 'Payment Follow-up',
      count: 22,
      icon: '💵',
      color: '#10b981',
      filter: 'payment-followup',
    },
  ];

  const handleCardClick = (filter: string) => {
    navigate(`/tasks?filter=${filter}`);
  };

  return (
    <div className="workspace">
      <header className="workspace-header">
        <div>
          <h1 className="workspace-title">My Workspace</h1>
          <p className="workspace-subtitle">Quick access to your most urgent tasks</p>
        </div>
        <select className="client-selector">
          <option>Healthcare Plus</option>
          <option>MediCare Services</option>
          <option>WellCare Group</option>
          <option>Prime Health Network</option>
        </select>
      </header>

      <div className="workspace-cards">
        {cards.map((card) => (
          <div
            key={card.title}
            className="workspace-card"
            onClick={() => handleCardClick(card.filter)}
            style={{ borderTop: `4px solid ${card.color}` }}
          >
            <div className="card-icon" style={{ backgroundColor: `${card.color}15` }}>
              <span style={{ fontSize: '2rem' }}>{card.icon}</span>
            </div>
            <div className="card-content">
              <h3 className="card-title">{card.title}</h3>
              <p className="card-count">{card.count}</p>
              <div className="card-arrow">→</div>
            </div>
          </div>
        ))}
      </div>

      <p className="workspace-hint">
        Click on a module above to view and process tasks directly
      </p>
    </div>
  );
};

export default MyWorkspace;
