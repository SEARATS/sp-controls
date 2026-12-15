// Each row is [label, default, help, optional editor settings].
globalThis.catalog = {
  Windows: [
    ['Remember window positions', true, 'Open each window at its last position.', {category:0}],
    ['Open centered', false, 'Center newly created windows.', {category:0}],
    ['Keep active window on top', true, 'Move the selected window above its siblings.', {category:2}],
    ['Window opacity', 95, 'Adjust background opacity.', {min:40, unit:'%',category:2}],
    ['Drag partly off-screen', true, 'Allow dragging a window beyond the left, right or bottom edge.'],
    ['Visible at the edge', 25, 'Keep this much of the window visible.', {unit:'px', max:150}],
    ['Maximize by double-click', true, 'Double-click the title bar to maximize the window.'],
    ['No size limits', false, 'Allow windows to expand beyond their usual dimensions.', {advanced:true}],
    ['Snap edges', true, 'Align nearby windows as you move them.'],
    ['Snap distance', 10, 'Set the distance at which edges snap together.', {unit:'px', max:60}],
    ['Resize docked windows', true, 'Adjust neighbouring windows when a divider moves.', {advanced:true}]
  ],
  Desktop: [
    ['Layout', 'Standard', 'Choose a desktop arrangement.', {choices:['Standard','Compact','Wide']}],
    ['Interface scale', 100, 'Size of text and controls.', {min:75,max:150,step:5,unit:'%'}],
    ['Show tooltips', true, 'Show extra detail when the pointer rests on a control.']
  ],
  'Tactical display': [
    ['Show labels', true, 'Show names beside symbols.'],
    ['Label size', 14, 'Choose a readable label size.', {min:10,max:28,unit:'px'}],
    ['Grid opacity', 50, 'Adjust grid line visibility.', {unit:'%',step:5}]
  ],
  'Event log': [
    ['Timestamps', true, 'Show the time of each event.'],
    ['History length', 50, 'Maximum number of entries to keep.', {min:10,max:500,step:10}],
    ['Time format', '24 hour', 'Choose a clock format.', {choices:['12 hour','24 hour']}]
  ],
  'Formation manager': [['Center on selection',true,'Keep the active item in view.'],['Show distances',true,'Label distances between entries.']],
  'Formation editor': [['Snap to grid',true,'Align positions to the grid.'],['Grid spacing',20,'Distance between lines.',{unit:'px',min:1}]],
  'In mission': [['Remember layout',true,'Restore your previous arrangement.'],['Show notifications',true,'Display new events as they happen.']]
};
