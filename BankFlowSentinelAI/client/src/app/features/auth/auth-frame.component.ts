import { Component } from '@angular/core';
import { GuillocheComponent } from '../../shared/guilloche.component';

/** The split layout shared by sign-in and registration. */
@Component({
  selector: 'app-auth-frame',
  imports: [GuillocheComponent],
  template: `
    <aside>
      <app-guilloche seed="BankFlow Sentinel" [detailed]="true" />
      <div class="words">
        <p class="brand">BankFlow Sentinel</p>
        <p class="line">Every payment is checked before it leaves.</p>
        <p class="note">An educational project, not a bank. All people, accounts and money here are simulated.</p>
      </div>
    </aside>
    <main><div class="inner"><ng-content /></div></main>
  `,
  styles: `
    :host { display: grid; grid-template-columns: minmax(0, 1.05fr) minmax(0, 1fr); min-height: 100vh; background: var(--white); }
    aside { position: relative; display: flex; overflow: hidden; background: var(--green-950); color: var(--white); }
    app-guilloche { position: absolute; top: 50%; left: 50%; width: max(125%, 118vh); color: var(--green-300); opacity: 0.5; transform: translate(-50%, -58%); }
    .words { position: relative; align-self: end; width: 100%; padding: 120px 48px 44px; background: linear-gradient(transparent, var(--green-950) 42%); }
    .brand { font: 700 19px/1.2 var(--display); }
    .line { margin-top: 12px; max-width: 15ch; font: 700 clamp(32px, 3.6vw, 50px)/1.08 var(--display); letter-spacing: -0.02em; }
    .note { margin-top: 20px; max-width: 46ch; color: #cfe6da; font-size: 14px; }
    main { display: grid; align-items: center; padding: 48px 24px; }
    .inner { width: 100%; max-width: 400px; margin: 0 auto; }
    @media (max-width: 860px) {
      :host { grid-template-columns: 1fr; grid-template-rows: auto 1fr; }
      app-guilloche { width: 130%; transform: translate(-50%, -50%); }
      .words { padding: 44px 24px 24px; background: linear-gradient(90deg, var(--green-950) 35%, transparent); }
      .line { font-size: 28px; }
      .note { margin-top: 12px; }
      main { align-items: start; padding-top: 36px; }
    }
  `,
})
export class AuthFrameComponent {}
