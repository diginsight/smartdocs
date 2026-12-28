---
title: "Default screenshot and navigation styles"
description: "Learn how SmartDocs formats screenshots, recognizes captions, and highlights the current article and space without a custom stylesheet."
date: "2026-12-22"
type: explanation
---

# Default screenshot and navigation styles

SmartDocs frames standalone screenshots, distinguishes marked code from marked text, and highlights the current page and space. You don't need a space stylesheet for these features.

## 🖍️ Marked text and inline code

Put the `==` markers outside the backticks to highlight code. The code keeps its monospace lettering, uses a regular font weight, and gets a stronger yellow at the same height as the surrounding highlight.

| Markdown | Result |
|---|---|
| `==current setting==` | ==current setting== |
| `` ==`DefaultTheme`== `` | ==`DefaultTheme`== |
| `` ==Set `RenderMode` to `Automatic` before saving.== `` | ==Set `RenderMode` to `Automatic` before saving.== |

In a marked sentence, only the code gets the stronger color and weight. Ordinary inline code and fenced blocks keep their usual styling.

## 🖼️ Screenshots and captions

Put a raster image in its own paragraph. For a caption, leave a blank line and italicize the entire next paragraph, including any links:

```markdown
![Settings window with the Display tab selected](images/display.png)

*Figure 1. Choose the display mode before saving.*
```

The browser centers the image, adds a subtle border and shadow, and limits its size to the article width, 960 pixels wide, and 70% of the viewport height. Select an unlinked screenshot to open the original in a new tab. If you've already linked the image, SmartDocs keeps your destination.

Inline images and SVG diagrams don't get a frame. An image in a table cell can have an italic caption after a line break. The table keeps its usual column sizing unless the space provides its own layout.

## 🎨 Navigation and theme overrides

The sidebar and the space switcher now use a tinted background and a stronger foreground. Previously, the space switcher could draw the selected name in the same color as its background.

SmartDocs derives the tint from `selected` and the text from `brand`, accounting for the theme's `Dark` setting. To inherit the defaults, omit `nav-active-bg` and `nav-active-fg` from the theme tokens. To keep a solid selection, set both together:

```json
{
  "nav-active-bg": "var(--selected)",
  "nav-active-fg": "var(--on-brand)"
}
```

## ✅ Conclusion

Keep branding and specialized table layouts in the site configuration. Remove duplicate screenshot and selection styles when adopting the shared defaults. The browser applies them to existing articles without regenerating stored Markdown renders.

## 📚 References

**[Configuration settings](../../../06.00-reference/01-configuration-settings.md)** 📘 [Official]

The settings reference explains how `StylesheetPath` loads a stylesheet for one space. Use it for layouts that shouldn't apply to other spaces.

<!--
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
article_metadata:
  filename: "overview.md"
-->