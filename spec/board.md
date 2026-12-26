# Board contract

Texts and accessible names come from `src/i18n/en.json`. The names below are part of the contract; everything about layout, drawing and wording around them is open.

- The page has one `h1`: "Slack Water".
- The visible period is 48 hours and starts at `from` in the URL (ISO time), by default the first midnight UTC at or before the earliest requested arrival among the calls that wait or need a new plan, or today when there are none. Buttons "Earlier" and "Later" move it by 24 hours.
- A region "Harbour chart" holds the berths, the bars, the closures and the tide. Every planned stay in view is a button in it named `{vessel}, berth {code}, {arrival}`, with the arrival written as `1 Mar 16:45`. Every closure in view shows its reason as text.
- The tide drawing is an image named "Tide height" with a text alternative that includes the next high water.
- A list "Waiting" holds waiting calls, a list "Needs a new plan" holds calls to replan. Each entry is a button whose name contains the vessel name. An empty list says "Nothing here".
- Choosing a call puts `call={id}` in the URL and opens a region "Plan {vessel}". A link with `call` opens the same state.
- That region shows the suggestion as text, `Berth {code}, {arrival}`, and a button "Accept suggestion". Without a slot it says "No slot fits in the next 48 hours" and has no accept button.
- It also has a select "Berth", a text field "Arrival (UTC)" that takes `2027-03-01 16:45`, and a button "Save plan". A field in the wrong format shows "Use the format 2027-03-01 16:45" and sends nothing.
- A 422 shows an alert that lists the text of every code from `violations` in `en.json`. The entered values stay.
- A 409 shows an alert "Someone else changed this call. The latest state is shown." and loads the new state, so that saving again works.
- Any other failed save shows an alert "The plan was not saved. Try again." and keeps the entered values.
- While a plan is being saved, neither button sends a second request.
- Loading the board shows a status "Loading the harbour". A failed load shows an alert "The harbour could not be loaded." and a button "Try again".
- At 1440 and at 390 pixels the page itself never scrolls sideways. A part of it may.
- Everything can be reached and used with the keyboard, focus is always visible, and the page passes an automated accessibility check.
