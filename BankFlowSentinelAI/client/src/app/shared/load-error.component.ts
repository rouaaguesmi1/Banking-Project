import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-load-error',
  template: `
    <div class="notice bad" role="alert">
      <p>{{ message() }}</p>
      <button type="button" class="button quiet" (click)="retry.emit()">Try again</button>
    </div>
  `,
})
export class LoadErrorComponent {
  readonly message = input.required<string>();
  readonly retry = output<void>();
}
