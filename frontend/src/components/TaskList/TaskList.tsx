import { useState, useRef } from 'react';
import { useQuery } from '@tanstack/react-query';
import { getTasks, type Task } from '../../services/api';
import TaskDetailModal from '../TaskDetail/TaskDetailModal';
import './TaskList.css';

const TaskList = () => {
  const [selectedTask, setSelectedTask] = useState<Task | null>(null);
  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [clientFilter, setClientFilter] = useState('all');
  const [currentPage, setCurrentPage] = useState(1);
  const [uploading, setUploading] = useState(false);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const { data, isLoading } = useQuery({
    queryKey: ['tasks', statusFilter, clientFilter, currentPage],
    queryFn: () =>
      getTasks({
        status: statusFilter !== 'all' ? statusFilter : undefined,
        pageNumber: currentPage,
        pageSize: 50,
      }),
  });

  const getPriorityColor = (priority: string) => {
    switch (priority.toLowerCase()) {
      case 'high':
      case 'urgent':
        return '#ef4444';
      case 'medium':
      case 'normal':
        return '#f59e0b';
      default:
        return '#9ca3af';
    }
  };

  const getStatusColor = (status: string) => {
    switch (status.toLowerCase()) {
      case 'pending':
        return '#9ca3af';
      case 'inprogress':
      case 'in progress':
        return '#f59e0b';
      case 'escalated':
        return '#ef4444';
      case 'completed':
        return '#10b981';
      default:
        return '#9ca3af';
    }
  };

  const handleFileUpload = async (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    if (!file) return;

    setUploading(true);
    try {
      const formData = new FormData();
      formData.append('file', file);

      const response = await fetch('http://localhost:5093/api/uploads', {
        method: 'POST',
        headers: {
          'X-Tenant-Id': '58A0BB25-4C06-4E2C-B5C8-8DA136FFB25C', // Lincare tenant ID for development
        },
        body: formData,
      });

      if (response.ok) {
        alert('File uploaded successfully! Tasks are being processed.');
        // Refresh the task list
        window.location.reload();
      } else {
        const error = await response.json();
        alert(`Upload failed: ${error.message || error.error || 'Unknown error'}`);
      }
    } catch (error) {
      alert(`Upload failed: ${error}`);
    } finally {
      setUploading(false);
      if (event.target) event.target.value = '';
    }
  };

  const filteredTasks = data?.tasks.filter((task) =>
    searchQuery
      ? task.invoiceNumber.toLowerCase().includes(searchQuery.toLowerCase()) ||
        task.customerName?.toLowerCase().includes(searchQuery.toLowerCase())
      : true
  );

  return (
    <div className="task-list-container">
      <header className="task-list-header">
        <div>
          <h1 className="page-title">Tasks</h1>
        </div>
        <div>
          <input
            type="file"
            accept=".csv"
            onChange={handleFileUpload}
            style={{ display: 'none' }}
            ref={fileInputRef}
          />
          <button
            className="upload-button"
            onClick={() => fileInputRef.current?.click()}
            disabled={uploading}
          >
            {uploading ? 'Uploading...' : 'Upload Tasks'}
          </button>
        </div>
      </header>

      <div className="filters-bar">
        <input
          type="text"
          placeholder="Search by claim number or client..."
          className="search-input"
          value={searchQuery}
          onChange={(e) => setSearchQuery(e.target.value)}
        />
        <select
          className="filter-select"
          value={clientFilter}
          onChange={(e) => setClientFilter(e.target.value)}
        >
          <option value="all">All Clients</option>
          <option value="healthcare-plus">Healthcare Plus</option>
          <option value="medicare-services">MediCare Services</option>
          <option value="wellcare-group">WellCare Group</option>
          <option value="prime-health">Prime Health Network</option>
        </select>
        <select
          className="filter-select"
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value)}
        >
          <option value="all">All Statuses</option>
          <option value="pending">Pending</option>
          <option value="inprogress">In Progress</option>
          <option value="escalated">Escalated</option>
          <option value="completed">Completed</option>
        </select>
      </div>

      {isLoading ? (
        <div className="loading">Loading tasks...</div>
      ) : (
        <>
          <div className="table-container">
            <table className="tasks-table">
              <thead>
                <tr>
                  <th>Claim Number</th>
                  <th>Priority</th>
                  <th>Status</th>
                  <th>Progress</th>
                  <th>Client</th>
                  <th>Assigned To</th>
                  <th>Time Spent</th>
                  <th>Balance</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {filteredTasks?.map((task) => (
                  <tr key={task.id}>
                    <td className="claim-number">{task.invoiceNumber}</td>
                    <td>
                      <span
                        className="badge"
                        style={{ backgroundColor: getPriorityColor(task.priority) }}
                      >
                        {task.priority}
                      </span>
                    </td>
                    <td>
                      <span
                        className="badge"
                        style={{ backgroundColor: getStatusColor(task.claimStatus) }}
                      >
                        {task.claimStatus}
                      </span>
                    </td>
                    <td>
                      <div className="progress-bar">
                        <div
                          className="progress-fill"
                          style={{
                            width: task.claimStatus === 'Completed' ? '100%' : '60%',
                          }}
                        ></div>
                      </div>
                    </td>
                    <td>{task.customerName || 'N/A'}</td>
                    <td>
                      {task.assignedTo ? task.assignedTo.substring(0, 8) + '...' : 'Unassigned'}
                    </td>
                    <td>0m</td>
                    <td>${task.balanceDue?.toFixed(2) || '0.00'}</td>
                    <td>
                      <button
                        className="view-button"
                        onClick={() => setSelectedTask(task)}
                      >
                        View
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="pagination">
            <button
              onClick={() => setCurrentPage((p) => Math.max(1, p - 1))}
              disabled={currentPage === 1}
            >
              Previous
            </button>
            <span>
              Page {currentPage} of {data?.totalPages || 1}
            </span>
            <button
              onClick={() => setCurrentPage((p) => p + 1)}
              disabled={currentPage >= (data?.totalPages || 1)}
            >
              Next
            </button>
          </div>
        </>
      )}

      {selectedTask && (
        <TaskDetailModal task={selectedTask} onClose={() => setSelectedTask(null)} />
      )}
    </div>
  );
};

export default TaskList;
