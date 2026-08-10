import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { ChatService } from '../core/chat.service';

interface Bubble {
  role: 'user' | 'assistant';
  text: string;
}

@Component({
  selector: 'app-chat',
  template: `
    <div class="chat">
      <header>
        <span>{{ conversationId() ? 'Conversation active' : 'No conversation' }}</span>
        <button (click)="startNew()" [disabled]="busy()">New</button>
        <button (click)="signOut()">Sign out</button>
      </header>

      <div class="messages">
        @for (bubble of messages(); track $index) {
          <div class="bubble" [class.user]="bubble.role === 'user'">
            <strong>{{ bubble.role }}</strong>
            <p>{{ bubble.text }}</p>
          </div>
        } @empty {
          <p class="empty">Start a conversation.</p>
        }
      </div>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }

      <div class="composer">
        <input [value]="draft()"
               (input)="draft.set($any($event.target).value)"
               (keyup.enter)="send()"
               placeholder="Type a message…" />
        <button (click)="send()" [disabled]="busy() || !draft().trim()">
          {{ busy() ? '…' : 'Send' }}
        </button>
      </div>
    </div>
  `,
  styles: `
    .chat { max-width: 44rem; margin: 2rem auto; display: grid; gap: 1rem; }
    header { display: flex; gap: 0.5rem; align-items: center; }
    header span { flex: 1; color: #666; font-size: 0.9rem; }
    .messages { display: grid; gap: 0.75rem; min-height: 20rem; }
    .bubble { padding: 0.6rem 0.8rem; border-radius: 0.5rem; background: #f2f2f2; }
    .bubble.user { background: #dceeff; }
    .bubble strong { font-size: 0.75rem; text-transform: uppercase; color: #666; }
    .bubble p { margin: 0.25rem 0 0; white-space: pre-wrap; }
    .composer { display: flex; gap: 0.5rem; }
    .composer input { flex: 1; padding: 0.6rem; font: inherit; }
    .empty, .error { color: #888; }
    .error { color: #b00020; }
  `
})
export class ChatComponent {
  private readonly chat = inject(ChatService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly conversationId = signal<string | null>(null);
  readonly messages = signal<Bubble[]>([]);
  readonly draft = signal('');
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  async startNew(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const conversation = await this.chat.createConversation('New chat');
      this.conversationId.set(conversation.id);
      this.messages.set([]);
    } catch {
      this.error.set('Could not start a conversation.');
    } finally {
      this.busy.set(false);
    }
  }

  async send(): Promise<void> {
    const text = this.draft().trim();
    if (!text || this.busy()) return;

    if (!this.conversationId()) {
      await this.startNew();
      if (!this.conversationId()) return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.draft.set('');
    this.messages.update(list => [...list, { role: 'user', text }]);

    try {
      const response = await this.chat.sendMessage(this.conversationId()!, text);
      this.messages.update(list => [...list, { role: 'assistant', text: response.reply }]);
    } catch {
      this.error.set('The message failed to send.');
    } finally {
      this.busy.set(false);
    }
  }

  signOut(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}