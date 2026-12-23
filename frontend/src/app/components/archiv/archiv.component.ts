import {Component, OnInit, signal} from '@angular/core';
import {DatePipe} from '@angular/common';
import {ConfirmationService} from 'primeng/api';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ShoppingList} from '../../entities/ShoppingList';
import {ShoppingListService} from '../../service/ShoppingList.service';

/** Shopping lists that have been put aside: restore them or delete them for good. */
@Component({
    selector: 'app-archiv',
    templateUrl: './archiv.component.html',
    styleUrls: ['./archiv.component.scss'],
    imports: [DatePipe, TranslatePipe]
})
export class ArchivComponent implements OnInit {
  readonly lists = signal<ShoppingList[]>([]);

  constructor(private shoppingListService: ShoppingListService, private confirmationService: ConfirmationService,
              private translate: TranslateService) {
  }

  ngOnInit(): void {
    this.load();
  }

  restore(list: ShoppingList) {
    // errors are already shown by the service; reload in both cases to show the real state
    this.shoppingListService.restoreShoppingList(list.id).subscribe({next: () => this.load(), error: () => this.load()});
  }

  remove(list: ShoppingList) {
    this.confirmationService.confirm({
      message: this.translate.instant('archive.confirm', {name: list.name}),
      header: this.translate.instant('archive.delete'),
      acceptLabel: this.translate.instant('admin-user.yes'),
      rejectLabel: this.translate.instant('admin-user.no'),
      accept: () => this.shoppingListService.deleteShoppingList(list)
        .subscribe({next: () => this.load(), error: () => this.load()})
    });
  }

  private load() {
    this.shoppingListService.getArchivedShoppingLists().subscribe({
      next: lists => this.lists.set(lists),
      error: () => this.lists.set([])
    });
  }
}
