---
name: prlab-ui-components
description: Create or modify reusable Blazor components in PRLab.UI, including variants, MudBlazor composition, scoped styling, interactive ManualTest examples and focused component tests.
---

# PRLab UI components

Follow the repository's AGENTS.md and the prlab-coding-guidelines skill, including its automated testing and definition of done.

## Inspect and choose an implementation

- Before implementing, inspect existing PRLab components, variants, styles, design tokens and icons. Check the installed MudBlazor version in UI/PRLab.UI/PRLab.UI.csproj and whether that version provides the required component or behavior.
- Prefer reusing an existing PRLab component, then a suitable MudBlazor component or behavior. Compose or wrap MudBlazor when needed for PRLab styling, variants and a consistent API.
- Reuse MudBlazor interaction, validation, accessibility and state-management behavior where it meets requirements. Implement custom behavior only when existing solutions cannot reasonably satisfy the requirements, and briefly explain the choice.
- Compose existing components wherever possible. Extend the base component with a named variant or suitable parameter for primarily visual differences such as color, icon placement, corner radius, size, spacing or emphasis.
- Keep the public API small and coherent. Avoid unrelated boolean flags. Create a new component when its responsibility, structure or interaction meaningfully differs. Avoid unrelated refactoring and speculative abstractions.

## Component structure

- Place components in the appropriate UI/PRLab.UI folder and follow existing namespace conventions.
- Name new reusable components with the Component suffix, for example IconComponent. Use the same name for the Razor file, matching partial class and companion files.
- Use ComponentName.razor for markup, ComponentName.razor.cs for C# logic in a matching partial class, and ComponentName.razor.css for Blazor CSS isolation.
- Keep C# logic out of @code blocks and avoid inline styles. Create companion files only when needed, and never add empty files.

## Styling and behavior

- Reuse the existing design tokens, CSS variables and icons. Inspect UI/PRLab.UI/wwwroot/css/design-tokens.css, wwwroot/icons, and the existing icon model and mapper.
- Use `rem` for authored component and preview layout dimensions, including font sizes, widths, heights, spacing, border radii, border widths and icon sizes. Use a 16px reference root font size when translating Penpot measurements or defining design tokens.
- Keep enum values and token names as their 16px reference measurements. Prefer simple rounded `rem` values such as `0.875rem`, `1rem`, `1.125rem`, `1.25rem` and `1.5rem`. Small differences from Penpot measurements are acceptable where they simplify the scale and preserve distinct options.
- Reuse existing `rem` tokens wherever possible. Use responsive limits such as `max-width: 100%` and avoid fixed pixel dimensions or fixed root font sizes. Keep SVG artwork coordinates in its viewBox units so the icon scales with its `rem` container. Where pointer interaction uses measured browser coordinates, calculate movement and thresholds from responsive geometry and convert rendered offsets to `rem`.
- Prefer supported MudBlazor theming, parameters and styling hooks over brittle internal CSS overrides. Account for CSS isolation when styling composed children, using scoped ancestor selectors and ::deep where necessary.
- Provide accessible labels, keyboard interaction, visible focus indicators and appropriate disabled states.
- Accept presentation data through parameters and expose user actions through EventCallback. Keep visual components independent of API clients, persistence and platform-specific implementations. Keep application rules and workout execution logic outside visual components.

## Manual examples and validation

- Every new component must have an interactive example in UI/PRLab.UI.ManualTest. Reuse a test page for the same component family or purpose. Otherwise, create a page and add its navigation entry.
- Name new manual test pages with the Page suffix, for example IconPage. Use the same name for the Razor file, matching partial class and companion files.
- Demonstrate relevant variants, states and interactions with mock data and no backend dependencies. Apply the same Razor, code-behind and scoped CSS conventions to test pages. Update existing examples whenever modifying a component.
- Add focused bUnit tests in UI/Tests/PRLab.UI.Tests for meaningful PRLab behavior, including changed behavior and regressions when applicable. Avoid tests that merely mirror markup or repeat MudBlazor's internal tests.
- Build UI/PRLab.UI.sln and run the relevant tests. Verify the affected behavior through the interactive example when practical. Report validation results and unresolved failures, and follow AGENTS.md for process cleanup.
