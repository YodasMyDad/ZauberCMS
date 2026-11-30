**Admin UI & UX work: mandatory guide.** Before you change anything in the ZauberCMS admin/backoffice UI, you **must** read [`Docs/ui-ux/UI-UX-GUIDE.md`](Docs/ui-ux/UI-UX-GUIDE.md) in full and follow it. That covers any Razor component, CSS, layout, tree, editor, dialog, dashboard, account page or installer screen. Its hard rules override anything else:
- **no dead or placeholder UI** (every control fully wired and tested end to end, otherwise left out);
- **no screen built without an approved mock-up** (`Docs/ui-ux/mockups/`, listed in `Docs/ui-ux/SCREENS.md`);
- **token values only** (`Docs/ui-ux/tokens/`), with no `!important`, no new inline `Style=` and no Tailwind in admin markup;
- **Radzen free Standard theme + `zauber-theme.css`** only;
- a **local scratch database** for every test;
- small commits on **`rework-2026`** only, and **never push, merge or force-push without Lee's explicit OK**.

Take tasks from [`Docs/ui-ux/ROADMAP.md`](Docs/ui-ux/ROADMAP.md), update its Status column as you go, and add a row to the guide's Progress and handover log before you stop.

@AGENTS.md
