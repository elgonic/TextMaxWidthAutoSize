### TextMaxWidthAutoSize

A layout helper for TextMeshPro (UGUI) that grows a label's width to fit its
text up to a fixed limit, then stops growing and shrinks the glyphs instead.

Typical use: chat bubbles, name plates, tooltips — anything that should hug
short text but never overflow a container.

#### Requirements

Attach it to a GameObject that already has:

- a `TMP_Text` component (`TextMeshProUGUI`)
- a `ContentSizeFitter` (added automatically via `[RequireComponent]`)

#### Behaviour

The component measures the width the text wants and switches between two states:

| Text fits within Max Width | `ContentSizeFitter.horizontalFit` | TMP Auto Size | Width         |
| -------------------------- | --------------------------------- | ------------- | ------------- |
| yes                        | `PreferredSize`                   | off           | follows text  |
| no                         | `Unconstrained`                   | on            | locked to max |

`verticalFit` is never touched, so height behaviour stays entirely under your
control through the `ContentSizeFitter` as authored.

#### Inspector

| Field           | Default | Meaning                                                  |
| --------------- | ------- | -------------------------------------------------------- |
| Max Width       | 400     | Upper bound on width, in the RectTransform's local units |
| Width Tolerance | 0.5     | Slack in the comparison, so sub-pixel overflow is ignored |

There are deliberately no font size fields. All sizing comes from the TMP
component itself:

| Value                 | Read from                                      |
| --------------------- | ---------------------------------------------- |
| Base size (not shrunk)| **Font Size**, or **Auto Size Max** while Auto Size is on |
| Shrink floor          | **Auto Size Min** — never written by this component |

TMP overwrites `fontSize` with the shrunken value while Auto Size is enabled,
which is why the base size is read from Auto Size Max in that state. The two
fields are handed over on each transition, so editing either one in the TMP
inspector makes it the new base.

> Set **Auto Size Min** yourself. TMP serializes it as `0` by default, which
> lets text shrink arbitrarily small.

#### Why it does not flicker at the boundary

The decision uses `LayoutUtility.GetPreferredWidth`, which for TMP resolves to
`preferredWidth`. TMP computes that with infinite margins, wrapping disabled and
no auto-size iteration:

```csharp
// TMP_Text.GetPreferredWidth()
float fontSize = m_enableAutoSizing ? m_fontSizeMax : m_fontSize;
Vector2 margin = k_LargePositiveVector2;
```

So the measurement depends only on the string and the base size — not on the
current RectTransform width, and not on how far Auto Size has shrunk the text.
Applying a state cannot change the next measurement, so there is no feedback
loop and no hysteresis is needed.

#### Cost

State is applied every `LateUpdate` (before the Canvas layout rebuild, so
changes land in the same frame), but a steady state costs almost nothing:

- `preferredWidth` is cached inside TMP behind `m_isPreferredWidthDirty`
- `horizontalFit`, `enableAutoSizing`, `fontSize` and `fontSizeMax` all have
  equality-guarded setters, so re-applying an unchanged value does not dirty
  the layout
- the RectTransform width is the one value without such a guard, so it is
  diffed explicitly before being written

#### Gizmo

The scene view always draws the limit, in the RectTransform's local space and
relative to its pivot, so it is correct for any pivot:

- a wire box at the current height and `Max Width` wide
- a vertical line at the limit, overhanging the box by 15%
- cyan while the width is still free, orange once clamped and Auto Size is on

#### Public API

```csharp
bool  IsClamped     // true once clamped to Max Width and auto-sizing
float BaseFontSize  // base size currently read from TMP
float MaxWidth      // get/set the limit at runtime (clamped to >= 1)
```

Marked `[ExecuteAlways]`, so both the state switching and the gizmo colour
update while editing, without entering play mode.
