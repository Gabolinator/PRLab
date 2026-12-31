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
- Use `SemanticColor` for reusable design intentions and `PaletteColor` for explicit primitive shades. Existing shared styling records use `ColorToken` to accept either enum. Resolve colors through the corresponding mappers, and reuse a primitive value wherever colors are identical while preserving independently configurable semantic roles. Keep component-specific colors and state calculations in scoped CSS, with component theme overrides in theme files only when necessary. Maintain theme-independent palette shade names and map semantic roles per theme.
- Use `rem` for authored component and preview layout dimensions, including font sizes, widths, heights, spacing, border radii, border widths and icon sizes. Use a 16px reference root font size when translating Penpot measurements or defining design tokens.
- Use the normalized dimensional scale in sizing.css as the design reference for future Penpot designs. The base unit is 0.25rem. Small dimensions may use half-steps of 0.125rem, medium dimensions use whole or two-unit steps, and large dimensions use progressively wider steps. Treat earlier Penpot measurements as visual references and select the closest appropriate existing token.
- Use BaseSize for height, width, icon size, minimum and maximum dimensions, spacing, padding and gaps. Names express scale units (Size4 = 1rem, Size1Half = 0.375rem), and CSS variables use corresponding names (--size-4, --size-1-5). Define dimensional values directly in rem in CSS. Map enums explicitly to CSS variables without using numeric enum values or pixel conversion.
- Keep BaseRadius as a dedicated normalized scale with its own CSS variables. Keep TextSize independent of BaseSize using the relative typography scale XXSmall, XSmall, Small, Medium, Large, XLarge, XXLarge, XXXLarge, and Size4XL through Size8XL. Use the corresponding --font-size-2xs through --font-size-8xl CSS variables, with direct rem values in typography.css and explicit enum mappings. Select the closest existing typography size while preserving visual hierarchy. Avoid purpose-specific primitive typography names. Use BaseRadius.Full (--radius-full: 9999rem) for pills and circles. Keep thin border widths as a dedicated family. Reuse primitive sizes for layout and preserve component variants independently from the primitive scale.
- Reuse existing `rem` tokens wherever possible. Use responsive limits such as `max-width: 100%` and avoid fixed pixel dimensions or fixed root font sizes. Keep SVG artwork coordinates in its viewBox units so the icon scales with its `rem` container. Where pointer interaction uses measured browser coordinates, calculate movement and thresholds from responsive geometry and convert rendered offsets to `rem`.
- Prefer supported MudBlazor theming, parameters and styling hooks over brittle internal CSS overrides. Account for CSS isolation when styling composed children, using scoped ancestor selectors and ::deep where necessary.
- Provide accessible labels, keyboard interaction, visible focus indicators and appropriate disabled states.
- Accept presentation data through parameters and expose user actions through EventCallback. Keep visual components independent of API clients, persistence and platform-specific implementations. Keep application rules and workout execution logic outside visual components.

## Shared styling parameters and presets

- Reuse the immutable records in `UI/PRLab.UI/Models/Styles` for parametrizable styling: `ComponentColors` for foreground, background and border colors; `InteractionColors` for hover and click colors; `ComponentDimensions` for height, width and radius; and `ComponentTypography` for text size, weight and font. Extend shared records only when a genuinely reusable styling need exists.
- Expose the styling records as component parameters and reuse the same records in presets. For composed components, use clearly named records for independently styled parts, such as `HandleColors`, `HandleInteractionColors`, `HandleDimensions`, `ControlColors`, `ControlDimensions` and `DetailTypography`. Apply the fields relevant to each part and forward styling to composed components through their shared styling parameters, including `TextComponent.Typography`.
- Define reusable presets as immutable records in `UI/PRLab.UI/Models/Presets`, with a `Default` preset and named factories for established variants. Use `with` expressions to derive variants and customize styling without mutating shared presets. Keep bound values and event callbacks independent of presets.
- Apply parameter precedence from lowest to highest: component defaults, the selected preset, explicitly supplied styling records, and explicitly supplied individual parameters. Preserve individual parameters where needed for granular overrides and compatibility. An explicit styling record replaces the corresponding preset record, including its nullable members; a null styling record inherits the corresponding preset or default record.
- Resolve preset and styling-record values before applying individual parameters, using `ParameterView.TryGetValue` or equivalent presence-aware logic. Explicit null individual values must override preset and styling-record values, including when removing a background, border, icon or interaction color. Do not use null-coalescing to resolve an explicitly supplied nullable individual parameter. Precedence must be independent of Razor attribute order and remain correct when parameters or presets change on subsequent renders.

- Keep established Penpot designs and meaningful reusable visual or behavioral variants as explicitly named immutable library preset factories, even when first demonstrated in ManualTest. Support caller-provided content where appropriate and keep presentation presets independent of runtime state.
- Put fixed experimental layouts, arbitrary styling combinations, localized example content and other test-only preset configurations in internal static factories under PRLab.UI.ManualTest/Factories. Reuse and derive from official presets. Keep interactive state, parameter precedence demonstrations and event callbacks in the pages. Avoid a separate factory for trivial single-parameter examples.
- Prefer named read-only preset collections for manual selection when an enum and switch merely repeat factory names. Retain enums for actual component concepts. Reuse meaningful state and layout factories for independently constructed scenarios.

- Organize large preset records as public sealed partial records in component-specific folders, preserving their namespace and public API. Keep stored configuration and defaults in the base file, forwarding properties in a Properties partial when warranted, and factory methods in responsibility-specific partials. Keep small cohesive presets in a single file.
- Compose named design factories from the closest generic visual style or parameterized family factory. Forward all accepted icon and content parameters, preserve established default visual values and named entry points, and avoid redundant assignments of inherited values. Preserve existing call signatures with overloads when introducing reusable family parameters.

## Content and localization

- Centralize library-owned default English labels, instructions, status text, accessibility text, unit abbreviations and user-visible validation messages in the static partial UIDefaultTexts class under UI/PRLab.UI/Content, grouped by component or functional category. Keep implementation identifiers and developer-facing exceptions in their owning code.
- Allow the consuming application to override every library-owned user-facing string, including independent accessibility labels and parameterized message templates. The application owns language selection, translation resources, culture and language changes. PRLab.UI must work without a localization service or resource configuration.
- Use immutable component-specific content records in Models/Content for components with several related text fields. Expose the same record through the component's Texts parameter and preset. Keep simple one- or two-field components on individual parameters. Keep content independent of presentation and behavior.
- Apply content precedence from defaults to preset to explicitly supplied content record to individual parameters, independent of Razor attribute order. Null content records inherit the preset, while explicit nullable individual values preserve their documented removal or fallback behavior. Reapply supplied content on rerenders, including language changes.
- Parent components own contextual labels for nested components. Forward those labels through child parameters or immutable preset copies. Keep child presets reusable independently, eliminate duplicated sources of displayed text, and avoid English sentence fragments by exposing full message templates.
- Include non-English and longer localized labels in affected manual examples. Test defaults, partial and complete replacement, explicit null overrides, rerenders, accessibility labels and contextual propagation.

## Manual examples and validation

- Every new component must have an interactive example in UI/PRLab.UI.ManualTest. Reuse a test page for the same component family or purpose. Otherwise, create a page and add its navigation entry.
- Name new manual test pages with the Page suffix, for example IconPage. Use the same name for the Razor file, matching partial class and companion files.
- Demonstrate relevant variants, states and interactions with mock data and no backend dependencies. Apply the same Razor, code-behind and scoped CSS conventions to test pages. Update existing examples whenever modifying a component.
- Demonstrate presets and grouped styling parameters in visualization pages, including individual overrides and explicit null overrides where supported. Add focused tests for styling precedence, null overrides, preset immutability and parameter changes on subsequent renders.
- Add focused bUnit tests in UI/Tests/PRLab.UI.Tests for meaningful PRLab behavior, including changed behavior and regressions when applicable. Avoid tests that merely mirror markup or repeat MudBlazor's internal tests.
- Build UI/PRLab.UI.sln and run the relevant tests. Verify the affected behavior through the interactive example when practical. Report validation results and unresolved failures, and follow AGENTS.md for process cleanup.
