# Board contract

Texts and accessible names come from `src/i18n/en.json`. The names below are part of the contract; everything about layout, drawing and wording around them is open.

- The page has one `h1`: "Slack Water".
- The visible period is 48 hours and starts at `from` in the URL (ISO time), by default the first midnight UTC at or before the earliest requested arrival among the calls that wait or need a new plan, or today when there are none. The default is chosen when the page opens and stays until the planner moves it. Buttons "Earlier" and "Later" move it by 24 hours.
- A region "Harbour chart" holds the berths, the bars, the closures and the tide. Every planned stay in view is a button in it named `{vessel}, berth {code}, {arrival}`, with the arrival written as `1 Mar 16:45`. Every closure in view shows its reason as text.
- The tide drawing is an image named "Tide height" with a text alternative that includes the next high water.
- A list "Waiting" holds waiting calls, a list "Needs a new plan" holds calls to replan. Each entry is a button whose name contains the vessel name and `Priority {n}`. An empty list says "Nothing here".
- Choosing a call puts `call={id}` in the URL and opens a region "Plan {vessel}". A link with `call` opens the same state.
- That region shows the suggestion as text, `Berth {code}, {arrival}`, and a button "Accept suggestion". Without a slot it says "No slot fits in the next 48 hours" and has no accept button.
- It also has a select "Berth", a text field "Arrival (UTC)" that takes `2027-03-01 16:45`, and a button "Save plan". A field in the wrong format shows "Use the format 2027-03-01 16:45" and sends nothing.
- A 422 shows an alert that lists the text of every code from `violations` in `en.json`. The entered values stay.
- A 409 shows an alert "Someone else changed this call. The latest state is shown." and loads the new state, so that saving again works.
- Any other failed save shows an alert "The plan was not saved. Try again." and keeps the entered values.
- A button "Plan the day" asks for a proposal for all calls in both lists. It is disabled when both are empty. Until the answer comes, a status says "Planning the day".
- The proposal opens a region "Day plan" with a list "Proposed stays", one entry `{vessel}, berth {code}, {arrival}` per stay in order of arrival, a list "Left out" with the vessel names when there are any, and the buttons "Accept plan" and "Discard". "Accept plan" is disabled when no stay is proposed. The board is loaded again with the proposal, so that every ship in it has a name. Proposed stays in view are also drawn in the chart, different from planned ones, and are not buttons there.
- "Accept plan" saves the whole proposal, closes the region and shows the new stays. "Discard" closes the region and sends nothing.
- A 409 or 422 on accepting closes the region, loads the new state and shows an alert "The harbour changed. Plan the day again." Any other failure of the proposal or of accepting it shows an alert "The day plan failed. Try again."; a proposal on the screen stays.
- While a plan is being saved, no button starts another save.
- Loading the board shows a status "Loading the harbour". A failed load shows an alert "The harbour could not be loaded." and a button "Try again".
- From 360 to 1920 pixels wide the page itself never scrolls sideways. A part of it may.
- Every bar, also a proposed one, shows the full name of its ship, in the bar or beside it, for names up to 30 characters and also for short stays and stays that begin or end outside the period. Nowhere on the page is text cut off, covered or on top of other text; what is scrolled out of view does not count.
- Every bar, planned or proposed, stands out from what is behind it: its fill or its outline has a contrast of at least 3 to 1.
- Everything can be reached and used with the keyboard, focus is always visible, and the page passes an automated accessibility check.
