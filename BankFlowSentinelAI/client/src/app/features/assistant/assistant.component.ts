import { Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { BankApiService } from '../../core/api/bank-api.service';
import { errorMessage } from '../../core/api/error-message';
import { AssistantAnswer } from '../../core/models/bank.models';

interface Exchange {
  id: number;
  question: string;
  answer: AssistantAnswer | null;
  error: string | null;
}

@Component({
  selector: 'app-assistant',
  imports: [FormsModule],
  templateUrl: './assistant.component.html',
  styleUrl: './assistant.component.css',
})
export class AssistantComponent {
  private readonly api = inject(BankApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly input = viewChild.required<ElementRef<HTMLInputElement>>('question');

  protected readonly examples = [
    'How much did I spend last month?',
    'Why is my payment under review?',
    'What was my last grocery purchase?',
    'How do I close an account?',
  ];

  /** Newest first, so the latest answer sits next to the question box. */
  protected readonly exchanges = signal<Exchange[]>([]);
  protected readonly busy = signal(false);
  protected typed = '';

  protected ask(question: string): void {
    const text = question.trim();
    if (!text) this.input().nativeElement.focus();
    if (!text || this.busy()) return;

    const id = this.exchanges().length;
    this.exchanges.update((all) => [{ id, question: text, answer: null, error: null }, ...all]);
    this.typed = '';
    this.busy.set(true);

    this.api
      .ask(text)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (answer) => this.finish(id, { answer }),
        error: (e: unknown) => this.finish(id, { error: errorMessage(e) }),
      });
  }

  private finish(id: number, result: Partial<Exchange>): void {
    this.exchanges.update((all) => all.map((x) => (x.id === id ? { ...x, ...result } : x)));
    this.busy.set(false);
  }
}
