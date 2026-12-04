# La Brisca — Systemic Tactical Card Battler

![Unity](https://img.shields.io/badge/Engine-Unity%206-000000?style=flat&logo=unity)
![Language](https://img.shields.io/badge/Language-C%23-239120?style=flat&logo=csharp)
![Focus](https://img.shields.io/badge/Role-Systems%20Design%20%26%20Architecture-blue?style=flat)
![Testing](https://img.shields.io/badge/Tests-62%20EditMode%20NUnit-brightgreen?style=flat)

**La Brisca** is a 1v1 tactical deckbuilder that reimagines the traditional Spanish trick-taking card game as a systemic combat battler. Rather than treating lost tricks as dead turns, every suit triggers asymmetric combat mechanics on **both wins and losses**, creating an emergent tug-of-war across two simultaneous win conditions: **HP depletion** and **Deck-Out attrition**.

> **[MEDIA PLACEHOLDER — Hero Gameplay GIF (30–45s)]**  
> *Insert a short gameplay clip showing a full trick cycle: playing cards to the table, Trump resolution, floating damage/shield/status feedback, and an Investment combo payoff.*

[Play in Browser](https://play.unity.com/en/games/e1351332-824f-44a0-8626-ab5dd1afa2ae/brisca)

---

## 1. Systemic Game Design & Core Loop

The design goal of this project was to preserve the recognizable trick-taking rules of classic *La Brisca* (trump suits, lead-suit priority, and non-linear card hierarchy) while transforming every card played into a multi-layered combat decision.

### 1.1 Dual Win/Loss Clocks
Matches are governed by two intersecting pressure systems that prevent stalling and force adaptive play:
* **Health Attrition (HP $\le 0$):** Direct damage, draw-triggered *Bleeding*, and *Thorns* retaliation punish greedy setups.
* **Deck Attrition (Deck-Out):** Players draw from personal decks at the end of each trick. Running out of cards in both hand and deck results in immediate defeat, making mill effects (*Golds* Win) a viable alternate win condition.

> **[MEDIA PLACEHOLDER — High-Level Gameplay & System Loop Diagram]**  
> *Insert a clean flowchart illustrating the turn lifecycle: Deal $\rightarrow$ Lead/Follow Play $\rightarrow$ `BriscaRules` Trick Evaluation $\rightarrow$ `CombatManager` Win/Loss Power Resolution $\rightarrow$ Draw & Status Hooks $\rightarrow$ Win/Loss Check.*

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

> **[MEDIA PLACEHOLDER — In-Game Screenshot / Annotated Trick Resolution]**  
> *Insert a screenshot of an active match annotated with callouts showing: Trump indicator, Player/Enemy HP & Shield bars, active Status Effects (Bleeding/Thorns), and banked Investment counter.*
![img] (guide-assets(img-1.png))

### 1.4 Emergent Mechanics & Feedback Loops
* **The Investment Engine (*Oros* Lose Loop):** Losing a trick with *Golds* banks that card's value into the player's `Investment` pool. The next time that player resolves any `Power` (such as *Swords* Direct Damage or *Golds* Deck Burn), the accumulated `Investment` is added to the card's base value and reset to `0`. Because losing with **Cups (*Copas*)** cleanses debuffs directly without invoking a `Power`, players can safely purge lethal *Bleeding* stacks while keeping their banked `Investment` intact.
* **Draw-Velocity Risk (*Bleeding* vs. Deck-Out):** *Bleeding* triggers on `OnAfterDrawnCard` rather than on a fixed turn timer. As players cycle their deck looking for Trump answers, every draw converts deck velocity directly into self-inflicted HP attrition.
* **Retaliation & Mitigation Layering (*Shield* + *Thorns*):** Incoming damage passes through a structured pipeline (`DamageContext`): *Shield* absorbs damage first, while *Thorns* triggers post-impact (`OnAfterReceiveDamage`) with recursion guards (`IsRetaliation`) to prevent infinite reflection loops between two *Thorns* holders.
