import * as signalR from '@microsoft/signalr';

const SIGNALR_HUB_URL = import.meta.env.VITE_API_BASE_URL?.replace('/api', '') || 'http://localhost:5000';

class SignalRService {
  private connection: signalR.HubConnection | null = null;
  private listeners: Map<string, Set<(data: any) => void>> = new Map();

  async connect(tenantId: string, userId?: string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      console.log('SignalR already connected');
      return;
    }

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(`${SIGNALR_HUB_URL}/hubs/dashboard`, {
        accessTokenFactory: () => localStorage.getItem('auth_token') || '',
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (retryContext) => {
          // Exponential backoff: 0s, 2s, 10s, 30s, then 60s
          if (retryContext.previousRetryCount === 0) return 0;
          if (retryContext.previousRetryCount === 1) return 2000;
          if (retryContext.previousRetryCount === 2) return 10000;
          if (retryContext.previousRetryCount === 3) return 30000;
          return 60000;
        },
      })
      .configureLogging(signalR.LogLevel.Information)
      .build();

    // Connection state handlers
    this.connection.onreconnecting((error) => {
      console.log('SignalR reconnecting...', error);
    });

    this.connection.onreconnected((connectionId) => {
      console.log('SignalR reconnected:', connectionId);
      // Rejoin groups after reconnection
      if (tenantId) {
        this.joinTenantGroup(tenantId);
      }
      if (userId) {
        this.joinUserGroup(userId);
      }
    });

    this.connection.onclose((error) => {
      console.log('SignalR connection closed:', error);
    });

    // Register server event handlers
    this.connection.on('TaskUpdated', (data) => {
      this.emit('TaskUpdated', data);
    });

    this.connection.on('MetricsUpdated', (data) => {
      this.emit('MetricsUpdated', data);
    });

    this.connection.on('FileProcessingComplete', (data) => {
      this.emit('FileProcessingComplete', data);
    });

    this.connection.on('JoinedGroup', (groupName) => {
      console.log('Joined SignalR group:', groupName);
    });

    this.connection.on('LeftGroup', (groupName) => {
      console.log('Left SignalR group:', groupName);
    });

    // Start connection
    try {
      await this.connection.start();
      console.log('SignalR connected');

      // Join tenant group
      if (tenantId) {
        await this.joinTenantGroup(tenantId);
      }

      // Join user group
      if (userId) {
        await this.joinUserGroup(userId);
      }
    } catch (error) {
      console.error('SignalR connection error:', error);
      throw error;
    }
  }

  async disconnect(): Promise<void> {
    if (this.connection) {
      await this.connection.stop();
      this.connection = null;
      this.listeners.clear();
      console.log('SignalR disconnected');
    }
  }

  async joinTenantGroup(tenantId: string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke('JoinTenantGroup', tenantId);
    }
  }

  async leaveTenantGroup(tenantId: string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke('LeaveTenantGroup', tenantId);
    }
  }

  async joinUserGroup(userId: string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke('JoinUserGroup', userId);
    }
  }

  // Event listener management
  on(eventName: string, callback: (data: any) => void): void {
    if (!this.listeners.has(eventName)) {
      this.listeners.set(eventName, new Set());
    }
    this.listeners.get(eventName)!.add(callback);
  }

  off(eventName: string, callback: (data: any) => void): void {
    const eventListeners = this.listeners.get(eventName);
    if (eventListeners) {
      eventListeners.delete(callback);
    }
  }

  private emit(eventName: string, data: any): void {
    const eventListeners = this.listeners.get(eventName);
    if (eventListeners) {
      eventListeners.forEach((callback) => {
        try {
          callback(data);
        } catch (error) {
          console.error(`Error in SignalR event handler for ${eventName}:`, error);
        }
      });
    }
  }

  isConnected(): boolean {
    return this.connection?.state === signalR.HubConnectionState.Connected;
  }
}

// Export singleton instance
export const signalRService = new SignalRService();

export default signalRService;
