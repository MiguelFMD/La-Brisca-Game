# La Brisca — Systemic Tactical Card Battler

![Unity](https://img.shields.io/badge/Engine-Unity%206-000000?style=flat&logo=unity)
![Language](https://img.shields.io/badge/Language-C%23-239120?style=flat&logo=csharp)
![Focus](https://img.shields.io/badge/Role-Systems%20Design%20%26%20Architecture-blue?style=flat)
![Testing](https://img.shields.io/badge/Tests-62%20EditMode%20NUnit-brightgreen?style=flat)

**La Brisca** is a 1v1 tactical deckbuilder that reimagines the traditional Spanish trick-taking card game as a systemic combat battler. Rather than treating lost tricks as dead turns, every suit triggers asymmetric combat mechanics on **both wins and losses**, creating an emergent tug-of-war across two simultaneous win conditions: **HP depletion** and **Deck-Out attrition**.

![gameplay](guide-assets/initial.gif)

[Play in Browser](https://play.unity.com/en/games/e1351332-824f-44a0-8626-ab5dd1afa2ae/brisca)

---

## 1. Systemic Game Design & Core Loop

The design goal of this project was to preserve the recognizable trick-taking rules of classic *La Brisca* (trump suits, lead-suit priority, and non-linear card hierarchy) while transforming every card played into a multi-layered combat decision.

### 1.1 Dual Win/Loss Clocks
Matches are governed by two intersecting pressure systems that prevent stalling and force adaptive play:
* **Health Attrition (HP $\le 0$):** Direct damage, draw-triggered *Bleeding*, and *Thorns* retaliation punish greedy setups.
* **Deck Attrition (Deck-Out):** Players draw from personal decks at the end of each trick. Running out of cards in both hand and deck results in immediate defeat, making mill effects (*Golds* Win) a viable alternate win condition.

![flowchart](guide-assets/lifecycle.png)

### 1.2 Trick-Taking Hierarchy & Base Value Mapping
In traditional *La Brisca*, a card's trick-winning strength is decoupled from its point value, and low cards (`2–7`) score `0` points. To ensure **no card is ever a dead draw** in combat, low ranks are floored to a base combat value of **`1`**, allowing every card to act as a systemic catalyst:

| Spanish Deck Rank | Trick Power Tier | Combat Base Value | Systemic Tactical Role |
| :--- | :---: | :---: | :--- |
| **Ace (*As*)** | 1st (Highest) | **11** | High-tempo finisher; massive burst or *Investment* spike |
| **Three (*Tres*)** | 2nd | **10** | Secondary heavy hitter; contests Aces under Trump |
| **King (*Rey*)** | 3rd | **4** | Mid-range board control and solid status scaling |
| **Knight (*Caballo*)** | 4th | **3** | Flexible tempo swing; reliable mid-tier utility |
| **Jack (*Sota*)** | 5th | **2** | Low-commitment probe or cheap defensive setup |
| **7, 6, 5, 4, 2** | 6th–10th | **1** *(floored from 0)* | **Intentional Losers:** Played to deliberately lose tricks and trigger Lose Powers |

### 1.3 The Asymmetric Win/Loss Suit Matrix
Every trick produces a **Winner** and a **Loser**, and both players trigger the systemic effect tied to the suit of the card they played. This inverts traditional trick-taking evaluation: playing a low-power card is often an offensive setup rather than a passive discard.

| Suit | Win Effect (Tempo & Pressure) | Lose Effect (Setup & Counter-Play) | Systemic Synergy |
| :--- | :--- | :--- | :--- |
| **Swords (*Espadas*)** | **Direct Damage:** Deals damage equal to card value to the opponent. | **Inflict Bleeding:** Applies *Bleeding* stacks to the trick winner; deals `1` damage and consumes `1` stack each time they draw a card. | Punishes aggressive card draw and bypasses static defense over time. |
| **Clubs (*Bastos*)** | **Gain Shield:** Grants temporary mitigation equal to card value. | **Gain Thorns:** Applies *Thorns* stacks to self; retaliates damage equal to stacks when hit by a direct source, then depletes. | Defensive counter-play against high-value *Swords* bursts. |
| **Cups (*Copas*)** | **Heal:** Restores HP equal to card value (capped at `MaxHealth`). | **Status Cleanse:** Purges all active status effects from self **without consuming banked `Investment`**. | Emergency reset button that preserves multi-turn combo setups. |
| **Golds (*Oros*)** | **Deck Burn:** Mills cards from the opponent's deck equal to card value. | **Bank Investment:** Stores card value as `Investment`, amplifying the next triggered `Power` before resetting to `0`. | Fuels high-impact combo turns or accelerates Deck-Out victories. |

![img](guide-assets/img-1.png)

### 1.4 Emergent Mechanics & Feedback Loops
* **The Investment Engine (*Oros* Lose Loop):** Losing a trick with *Golds* banks that card's value into the player's `Investment` pool. The next time that player resolves any `Power` (such as *Swords* Direct Damage or *Golds* Deck Burn), the accumulated `Investment` is added to the card's base value and reset to `0`. Because losing with **Cups (*Copas*)** cleanses debuffs directly without invoking a `Power`, players can safely purge lethal *Bleeding* stacks while keeping their banked `Investment` intact.
* **Draw-Velocity Risk (*Bleeding* vs. Deck-Out):** *Bleeding* triggers on `OnAfterDrawnCard` rather than on a fixed turn timer. As players cycle their deck looking for Trump answers, every draw converts deck velocity directly into self-inflicted HP attrition.
* **Retaliation & Mitigation Layering (*Shield* + *Thorns*):** Incoming damage passes through a structured pipeline (`DamageContext`): *Shield* absorbs damage first, while *Thorns* triggers post-impact (`OnAfterReceiveDamage`) with recursion guards (`IsRetaliation`) to prevent infinite reflection loops between two *Thorns* holders.

---

## 2. C# Software Architecture & Systems Engineering

The codebase follows a strict **Domain–Presentation separation**, isolating core rules, combat math, and player state in pure C# classes completely decoupled from Unity's scene graph, `MonoBehaviour` lifecycle, and Canvas UI hierarchies.

### 2.1 Pure C# Domain Model (`PlayerState` & `Deck`)
All runtime match state lives inside engine-agnostic C# objects that communicate outward exclusively through C# `Action` events:
* **Encapsulated State (`PlayerState`):** Tracks `CurrentHealth`, `CurrentShield`, `Investment`, `Hand`, `Deck`, `PlayedCard`, and `activeStatusEffects`. State mutations emit granular observer events (`onPlayerHealthChanged`, `onShieldChanged`, `onInvestmentChanged`, `onStatusEffectChanged`, `onCardPlayed`, `onPlayerDeath`), allowing UI views to react without polling in `Update()`.
* **Purpose-Built Deck Structures (`Deck`):** Separates card zones using explicit data structures—a FIFO `Queue<CardStatus>` (`deckCards`) for draw order, a LIFO `Stack<CardStatus>` (`deadCards`) for discarded/burned cards and revival mechanics, and a persistent `addedCards` stack for run-progression deckbuilding across encounters.
* **Seeded Fisher–Yates Shuffle:** `Deck.InitialShuffle(int? seed = null)` uses `System.Random` with an optional seed parameter, enabling deterministic deck ordering for reproducible debugging and automated testing.

### 2.2 Stateless Rules Engine (`BriscaRules`)
All trick-taking and win-condition logic is extracted into a static, side-effect-free utility class (`BriscaRules`):
* **Decoupled Power vs. Point Valuation:** The `Rank` enum (`Two, Four, Five, Six, Seven, Jack, Knight, King, Three, Ace`) is ordered by trick-taking hierarchy so high-tier comparisons (`Ace > Three > King...`) resolve natively, while `CalculateCardValue(CardData)` maps ranks to combat values (`11, 10, 4, 3, 2`, with low cards floored to `1`).
* **Deterministic Trick Resolution:** `CalculateTrickWinner(Suit triumphSuit, PlayerState firstPlayer, PlayerState secondPlayer)` evaluates trump priority, lead-suit follow rules, and exact-card ties (returning `null` on draw), outputting a clean `TrickResult` DTO (`winner`, `loser`).
* **Dual End-of-Match Evaluation:** `CheckGameOverConditions` and `CheckForWinner` evaluate both HP depletion (`CurrentHealth <= 0`) and deck/hand exhaustion (`HasNoCardsLeft()`).

### 2.3 Context-Driven Damage Pipeline (`DamageContext`)
Rather than mutating HP directly (`target.Health -= amount`), all damage is reified into a `DamageContext` payload (`Source`, `Target`, `DamageType` `{Trick, Bleeding, Thorns}`, `Amount`, and `IsRetaliation`) processed sequentially by `PlayerState.TakeDamage`:

1. **Death Guard:** Early-outs if `IsDead` is already true to prevent redundant death triggers.
2. **Mitigation Layer:** Subtracts `CurrentShield` from incoming `ctx.Amount` before applying any remaining `amountLeft` to `CurrentHealth`.
3. **Deferred Cleanup & Reactive Hooks:** Iterates backward over `activeStatusEffects` to safely purge `0`-stack effects and invoke `OnAfterReceiveDamage(ctx)` hooks (such as *Thorns* retaliation) without collection-modification exceptions.
4. **Type-Safe Effect Stacking:** `PlayerState.AddStatusEffect` deduplicates active statuses by runtime class (`statusEffect.GetType() == newStatusEffect.GetType()`), accumulating `Stacks` on existing instances rather than spawning duplicate entries.

### 2.4 Polymorphic Power System (`Power : IPowerEffect`)
Suit outcomes are decoupled from `CombatManager` via an extensible `Power` base class implementing `IPowerEffect`:
* **Centralized Resource Consumption:** `Power.Activate(CardData cardData, PlayerState source, PlayerState target)` captures the caster's banked `source.Investment` into `powerInvested` and immediately calls `source.ClearInvestment()` in the base method. Concrete subclasses (`PowerDamage`, `PowerBleed`, `PowerShield`, `PowerThorns`, `PowerHeal`, `PowerBurnCards`, `PowerInvestment`) simply call `base.Activate(...)` and sum `BriscaRules.CalculateCardValue(cardData) + powerInvested`, ensuring consistent scaling across all combat effects without duplicating resource logic.
* **Intentional Cleanse Exception:** When a player loses a trick with **Cups (*Copas*)**, `CombatManager.ApplyLoserPower` calls `loser.ClearStatus()` directly instead of instantiating a `Power` subclass—deliberately bypassing `base.Activate()` so players can purge lethal debuffs without forfeiting their stored `Investment`.

### 2.5 Hook-Based Status Effects (`StatusEffect`)
Reactive combat modifiers inherit from an abstract `StatusEffect` base class that manages stack counts (`AddStacks`, `ReduceStack`, `ClearStacks`) and exposes virtual lifecycle hooks (`OnBeforeReceiveDamage`, `OnAfterReceiveDamage`, `OnAfterDrawnCard`, `OnTurnEnd`, `OnTrickWon`):
* **Draw-Triggered Attrition (`BleedingEffect`):** Overrides `OnAfterDrawnCard(PlayerState player)` to decrement one stack and route a `1`-damage `DamageContext` (`DamageType.Bleeding`) back through `TakeDamage`, meaning *Bleeding* interacts naturally with *Shield* mitigation and self-purges on the exact draw that depletes its final stack.
* **Loop-Safe Retaliation (`ThornsEffect`):** Overrides `OnAfterReceiveDamage(DamageContext ctx)` to reflect damage equal to `Stacks` (`DamageType.Thorns`, `IsRetaliation = true`) and consume itself (`ClearStacks()`). Includes explicit guard clauses (`if (ctx.IsRetaliation || ctx.Source == null) return;`) to prevent infinite reflection loops when both players hold *Thorns* and safely ignore null-source damage such as *Bleeding*.

### 2.6 Finite State Machine & Event-Driven Flow Orchestration
Rather than coordinating turn phases with boolean flags or nested coroutines, match flow is driven by a **Finite State Machine (FSM)** paired with decoupled `ScriptableObject` event channels:
* **Explicit Trick State Machine (`TrickManager` & `TrickState`):** Manages trick progression through discrete state objects (`TrickDealingState`, play/resolution states, `TrickCleanUpState`) via `ChangeState(TrickState newState)`, enforcing clean `Exit()` / `Enter()` lifecycle transitions and exposing `currentStateName` in the Inspector for live runtime debugging. Presentation callbacks (`onCardAnimationEnded`, `onCardWinnerAnimationEnded`) route back into the active state (`currentState?.AnimationEnded()`) so game logic waits for visual completion without knowing animation durations.
* **Single-Responsibility Match Lifecycle (`GameManager`):** Acts as a lightweight event router that listens to `onPlayerDeath` (`PlayerGameEvent`) and branches cleanly into `onPlayerVictory` or `onGameOver`, completely separated from UI object pooling or scene persistence.
* **Data-Driven Encounter Progression (`LevelManager`):** Steps sequentially through an inspector-configured `EnemyType[] levels` array, injecting each enemy's `DeckType` and `health` into the opponent entity on `onNextLevelStarted` / `onGameRestarted` and firing `onGameFinished` once the final encounter is cleared.
* **Strict Lifecycle Hygiene:** Every manager pairs `OnEnable` subscriptions with matching `OnDisable` unsubscriptions to prevent persistent `ScriptableObject` listener leaks across match resets, and enforces `OnValidate()` null checks on all required event assets.

### 2.7 Event Channels, Visual Orchestration & UI Object Pooling
To keep UI presentation completely isolated from gameplay logic without relying on Singletons or cross-view references, the presentation layer combines **ScriptableObject Event Channels**, a **Service Locator Pool**, and a dedicated **Visual Orchestrator**:

* **Dual-Mode Event Channels (`BaseGameEvent<T>` & `GameEvent`):** Generic `ScriptableObject` event assets support both Inspector-wired `BaseGameEventListener<T>` components (iterated safely in reverse during `Raise`) and C# `Action<T>` delegates (`OnRaised`). Typed channels (`CardGameEvent` carrying `CardStatus`, `PlayerGameEvent`) broadcast match state changes without coupling emitters to listeners.
* **Owner-Filtered Views & $O(1)$ Visual Mapping (`Hand` & `HandView`):** `Hand` manages logical `CardStatus` instances (enforcing `[Range(1, 10)] int maxCardsAmount`) and raises `onAddedCard`, `onCardPlayed`, and `onClearHand`. Both player and enemy `HandView` instances subscribe to the same global event assets, filter payloads by owner (`cardStatus.owner != playerHand.playerOwner.state`), and track active cards in a `Dictionary<CardStatus, CardDisplay>` for instant $O(1)$ extraction without hierarchy searches.
* **Singleton-Free Object Pooling (`CardPoolSO` & `CardPoolManager`):** Replaces global singletons with a `CardPoolSO` Service Locator exposing `RequestCard` (`Func<CardDisplay>`) and `ReturnCard` (`Action<CardDisplay>`) delegates. `CardPoolManager` binds to the asset in `OnEnable` and recycles `CardDisplay` instances via a `Queue<CardDisplay>` stored inside a Canvas-bound `RectTransform`, ensuring pooled UI elements never leave the Canvas hierarchy.
* **Canvas-Safe Visual Orchestration (`BoardVisualManager`):** Mediates between `HandView` and the table without either view referencing the other. Upon `onCardToTable`, `BoardVisualManager` extracts the `CardDisplay`, reparents it to `canvasRoot` (`SetParent(canvasRoot, true)`), interpolates in World Space (`RectTransform.position` with an `AnimationCurve`) to prevent anchor/pivot distortion across layout groups, snaps it cleanly into `tableRectTransform` (`anchoredPosition = Vector2.zero`), and raises `onCardAnimationEnded` to resume the `TrickManager` FSM. Winner highlights (`AnimateCardWinner`) dynamically manage sibling draw order (`SetSiblingIndex`) and scale curves before recycling cards back through `CardPoolSO`.

---

## 3. Data-Driven Pipeline & Designer Tooling

Content creation and encounter balancing are decoupled from C# code so designers can author new cards, decks, and enemy progression directly inside the Unity Editor:

* **Modular ScriptableObject Assets:**
  * `CardData`: Defines card identity (`cardSprite`, `cardSuit`, `cardRank`) as reusable assets.
  * `DeckType`: Composes ordered or thematic card pools (`CardData[] cards`).
  * `EnemyType`: Pairs an encounter's `DeckType` with its starting `health` pool, consumed sequentially by `LevelManager`.
* **Automated Asset Naming (`CardData.OnValidate`):** Includes an Editor-only (`#if UNITY_EDITOR`) `OnValidate` hook scheduled via `EditorApplication.delayCall` that automatically renames the physical `.asset` file via `AssetDatabase.RenameAsset` to `{cardRank}_of_{cardSuit}` whenever serialized fields are edited—preventing naming drift across the deck.
* **Inspector Ergonomics & Defensive Validation:** Uses `[Range]` sliders and `AnimationCurve` fields for animation pacing and hand limits (`BoardVisualManager`, `Hand`), `[Tooltip]` guidance on encounter arrays (`LevelManager`), and `OnValidate()` null checks across managers that log explicit `[Critical]` errors in EditMode before entering Play Mode.

---

## 4. AI-Assisted Automated Verification (62 EditMode Unit Tests)

> **[MEDIA PLACEHOLDER — Unity Test Runner Screenshot]**  
> *Insert a screenshot of Unity's Test Runner window showing all 62 EditMode tests passing in green.*

### Engineering Rationale: Architecture First, Boilerplate Automated
The **62 NUnit EditMode tests** (`CombatPowersTests` and `BriscaRulesTest`) were generated with AI assistance rather than hand-written line by line. Writing repetitive assertion boilerplate adds zero architectural or game design value; the core engineering effort went into **designing a pure-C#, stateless domain layer** (`BriscaRules`, `CombatManager`, `PlayerState`, `Deck`, `Power`, `StatusEffect`) decoupled from Unity's scene graph and UI lifecycle so the entire combinatorial rule space could be verified in milliseconds without entering Play Mode.

### Validated Edge Cases & Rule Coverage
* **Brisca Hierarchy & Combat Value Tables:** Verifies trick-winning precedence (`Ace > Three > King > Knight > Jack > 7..2`), trump overrides, lead-suit following, exact-card draws, and low-rank value flooring (`2–7` mapped to `1`).
* **Asymmetric Suit Matrix & Investment Chains:** Validates all 8 win/loss suit triggers (*Swords*, *Clubs*, *Cups*, *Golds*), multi-turn `Investment` stacking and reset behavior, and the intentional *Cups* lose exception that cleanses statuses without consuming banked `Investment`.
* **Reactive Status Edge Cases:** Tests *Bleeding* draw-triggered attrition and shield absorption, *Thorns* single-hit retaliation, `IsRetaliation` infinite-loop prevention when both players hold *Thorns*, and `Source == null` safety against non-targeted damage.
* **Attrition & End-of-Match Clocks:** Verifies `Deck.BurnCards` boundary clamping on near-empty decks, `HasNoCardsLeft()` checks across hand and deck, and dual game-over conditions.

---

## 5. Architectural Refactoring Post-Mortem

Across 157 commits, the project evolved from a rapid game-jam prototype into a decoupled, testable architecture through four targeted refactors:

1. **Decoupling Gameplay & "AI" from UI Hierarchies:** Extracted card selection and power execution out of `CardDisplay` and `RectTransform` child lookups into pure `PlayerState` and `CombatManager` domain models.
2. **Eliminating Persistent `ScriptableObject` Event Leaks:** Audited event lifecycles across `TrickManager`, `GameManager`, `LevelManager`, `BoardVisualManager`, and `HandView` to pair `OnEnable` subscriptions with `OnDisable` unsubscriptions, preventing zombie listeners across encounter resets.
3. **Replacing Brittle Flags with an Explicit FSM:** Replaced boolean turn locks and coroutine timers with discrete `TrickState` classes orchestrated by `TrickManager` and synchronized via `onCardAnimationEnded` / `onCardWinnerAnimationEnded` events.
4. **Hardening Editor & EditMode Lifecycles:** Added null-safe component guards in `Player.Reset()` and initialized `Deck` inside the `PlayerState` constructor so domain objects can be instantiated and tested outside active scenes.

---

## 6. Repository Structure & Quick Start

```text
Assets/
├── Art/             # Card sprites, UI elements, and visual shaders
├── Code/            # Pure C# domain rules, combat pipeline, FSM, SO events & UI views
├── Level/           # CardData, DeckType, EnemyType, and GameEvent ScriptableObject assets
├── Settings/        # URP and Input System configuration
└── Tests/           # NUnit EditMode test suites (CombatPowersTests & BriscaRulesTest)
```

### Running the Project
1. Clone the repository and open the root folder in **Unity 6** (URP).
2. Open the main combat scene inside `Assets/` and press **Play** to run through the sequential `EnemyType` encounters.
3. To run the automated test suite, open **Window > General > Test Runner**, select the **EditMode** tab, and click **Run All**.
