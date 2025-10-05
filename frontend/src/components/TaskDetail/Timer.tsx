import { useState, useEffect } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { addTimeEntry } from '../../services/api';

interface TimerProps {
  taskId: string;
}

const Timer = ({ taskId }: TimerProps) => {
  const queryClient = useQueryClient();
  const [seconds, setSeconds] = useState(0);
  const [isRunning, setIsRunning] = useState(false);

  const addTimeMutation = useMutation({
    mutationFn: (durationSeconds: number) =>
      addTimeEntry(taskId, { durationSeconds, type: 'Timer' }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['time-entries', taskId] });
    },
  });

  useEffect(() => {
    let interval: ReturnType<typeof setInterval> | null = null;

    if (isRunning) {
      interval = setInterval(() => {
        setSeconds((s) => s + 1);
      }, 1000);
    }

    return () => {
      if (interval) clearInterval(interval);
    };
  }, [isRunning]);

  const formatTime = (totalSeconds: number) => {
    const mins = Math.floor(totalSeconds / 60);
    const secs = totalSeconds % 60;
    if (mins === 0) {
      return `${secs}s`;
    }
    return `${mins}m ${secs}s`;
  };

  const handleStart = () => {
    setIsRunning(true);
  };

  const handleStop = () => {
    setIsRunning(false);
    const confirmed = window.confirm(`Save time entry of ${formatTime(seconds)}?`);
    if (confirmed) {
      addTimeMutation.mutate(seconds);
      setSeconds(0);
    }
  };

  return (
    <div className="timer-section">
      <h3 className="timer-title">Time Tracking</h3>
      <div className="timer-display">
        <span className="timer-value">{formatTime(seconds)}</span>
        {!isRunning ? (
          <button className="timer-button start" onClick={handleStart}>
            ▶ Start
          </button>
        ) : (
          <button className="timer-button stop" onClick={handleStop}>
            Stop
          </button>
        )}
      </div>
    </div>
  );
};

export default Timer;
