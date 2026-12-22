import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { SwapProposalDto, SwapsService } from '../swaps.service';

const LOAD_ERROR = 'Unable to load the swap proposals.';
const APPLY_ERROR = 'The swap could not be applied. Nothing was changed.';

@Component({
  selector: 'app-swaps-page',
  templateUrl: './swaps-page.html',
  styleUrl: './swaps-page.css',
})
export class SwapsPage implements OnInit {
  private readonly swapsService = inject(SwapsService);
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly allProposals = signal<readonly SwapProposalDto[]>([]);
  // Dismissing only hides a proposal in this page: the requests stay pending and may be proposed again.
  private readonly dismissedKeys = signal<ReadonlySet<string>>(new Set());

  protected readonly proposals = computed(() =>
    this.allProposals().filter(proposal => !this.dismissedKeys().has(this.keyOf(proposal))));
  private readonly selectedKey = signal<string | null>(null);

  // Falls back to the first proposal when nothing is selected or the selection disappeared after a refresh.
  protected readonly selected = computed(() => {
    const proposals = this.proposals();
    return proposals.find(proposal => this.keyOf(proposal) === this.selectedKey()) ?? proposals[0] ?? null;
  });
  protected readonly isLoading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly applyingKey = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
    this.realtime.refreshOnChange(this.destroyRef, () => this.load());
  }

  protected keyOf(proposal: SwapProposalDto): string {
    return proposal.steps.map(step => step.changeRequestId).join('-');
  }

  protected select(proposal: SwapProposalDto): void {
    this.selectedKey.set(this.keyOf(proposal));
  }

  protected reload(): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.isLoading.set(true);
    this.load();
  }

  protected dismiss(proposal: SwapProposalDto): void {
    this.dismissedKeys.update(keys => new Set(keys).add(this.keyOf(proposal)));
  }

  protected apply(proposal: SwapProposalDto): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.applyingKey.set(this.keyOf(proposal));

    this.swapsService.apply(proposal.steps.map(step => step.changeRequestId)).subscribe({
      next: () => {
        this.applyingKey.set(null);
        this.successMessage.set(`Swap applied: ${proposal.steps.length} students changed group in ${proposal.studyBlockName}.`);
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.applyingKey.set(null);
        this.errorMessage.set(this.describe(error, APPLY_ERROR));
        this.load();
      },
    });
  }

  private load(): void {
    this.swapsService.getProposals().subscribe({
      next: proposals => {
        this.allProposals.set(proposals);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set(LOAD_ERROR);        this.isLoading.set(false);
      },
    });
  }

  // The API explains a refusal in the title of its ProblemDetails (outdated request, already decided…).
  private describe(error: HttpErrorResponse, fallback: string): string {
    return typeof error.error?.title === 'string' ? error.error.title : fallback;
  }
}
