import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { type Task, updateTask, escalateTask } from '../../services/api';
import Timer from './Timer';
import './TaskDetailModal.css';

interface TaskDetailModalProps {
  task: Task;
  onClose: () => void;
}

const TaskDetailModal = ({ task, onClose }: TaskDetailModalProps) => {
  const queryClient = useQueryClient();
  const [formData, setFormData] = useState({
    resolutionCategory: task.resolutionCategory || '',
    rootCauseCategory: '',
    rootCauseDetail: '',
    resolutionAction: '',
    notes: task.notes || '',
  });

  const updateMutation = useMutation({
    mutationFn: (data: any) => updateTask(task.id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['tasks'] });
      onClose();
    },
  });

  const escalateMutation = useMutation({
    mutationFn: (justification: string) => escalateTask(task.id, justification),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['tasks'] });
      onClose();
    },
  });

  const handleSave = () => {
    updateMutation.mutate({
      resolutionCategory: formData.resolutionCategory,
      notes: formData.notes,
    });
  };

  const handleEscalate = () => {
    const justification = prompt('Please provide escalation justification:');
    if (justification) {
      escalateMutation.mutate(justification);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-content" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <div>
            <h2 className="modal-title">
              Claim {task.invoiceNumber}
            </h2>
            <p className="modal-subtitle">{task.customerName}</p>
          </div>
          <button className="close-button" onClick={onClose}>
            ×
          </button>
        </div>

        <div className="modal-body">
          <div className="status-row">
            <span className="priority-badge" style={{ backgroundColor: '#ef4444' }}>
              {task.priority}
            </span>
            <span className="status-badge" style={{ backgroundColor: '#9ca3af' }}>
              {task.claimStatus}
            </span>
          </div>

          <Timer taskId={task.id} />

          <div className="form-section">
            <label className="form-label">
              Resolution Category <span className="required">*</span>
            </label>
            <select
              className="form-select"
              value={formData.resolutionCategory}
              onChange={(e) =>
                setFormData({ ...formData, resolutionCategory: e.target.value })
              }
            >
              <option value="">Select resolution category...</option>
              <option value="Claim Resubmitted">Claim Resubmitted</option>
              <option value="Authorization Obtained">Authorization Obtained</option>
              <option value="Documentation Provided">Documentation Provided</option>
              <option value="Corrected and Resubmitted">Corrected and Resubmitted</option>
            </select>
          </div>

          <div className="form-section">
            <label className="form-label">Root Cause Category</label>
            <select
              className="form-select"
              value={formData.rootCauseCategory}
              onChange={(e) =>
                setFormData({ ...formData, rootCauseCategory: e.target.value })
              }
            >
              <option value="">Select root cause...</option>
              <option value="Missing Information">Missing Information</option>
              <option value="Coding Error">Coding Error</option>
              <option value="Eligibility Issue">Eligibility Issue</option>
            </select>
          </div>

          <div className="form-section">
            <label className="form-label">Resolution/Action Taken</label>
            <select
              className="form-select"
              value={formData.resolutionAction}
              onChange={(e) =>
                setFormData({ ...formData, resolutionAction: e.target.value })
              }
            >
              <option value="">Select action...</option>
              <option value="Corrected and resubmitted">Corrected and resubmitted</option>
              <option value="Requested from provider">Requested from provider</option>
              <option value="Obtained authorization">Obtained authorization</option>
              <option value="Voided duplicate">Voided duplicate</option>
              <option value="Updated patient demographics">Updated patient demographics</option>
              <option value="Contacted insurance">Contacted insurance</option>
            </select>
          </div>

          <div className="form-section">
            <label className="form-label">Notes</label>
            <textarea
              className="form-textarea"
              placeholder="Add notes about this task..."
              rows={4}
              value={formData.notes}
              onChange={(e) => setFormData({ ...formData, notes: e.target.value })}
            />
          </div>
        </div>

        <div className="modal-footer">
          <button className="secondary-button" onClick={handleEscalate}>
            Escalate
          </button>
          <button
            className="primary-button"
            onClick={handleSave}
            disabled={!formData.resolutionCategory}
          >
            Save Changes
          </button>
        </div>
      </div>
    </div>
  );
};

export default TaskDetailModal;
