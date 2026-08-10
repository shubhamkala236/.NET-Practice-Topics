import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

export interface Conversation {
  id: string;
  title: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface StoredMessage {
  sequence: number;
  role: string;
  contentJson: string;
  createdAt: string;
}

@Injectable({ providedIn: 'root' })
export class ChatService {
  private readonly http = inject(HttpClient);

  listConversations(): Promise<Conversation[]> {
    return firstValueFrom(this.http.get<Conversation[]>('/api/conversations'));
  }

  createConversation(title: string): Promise<Conversation> {
    return firstValueFrom(
      this.http.post<Conversation>('/api/conversations', { title })
    );
  }

  sendMessage(conversationId: string, message: string): Promise<{ reply: string }> {
    return firstValueFrom(
      this.http.post<{ reply: string }>(
        `/api/conversations/${conversationId}/messages`,
        { message }
      )
    );
  }
}