// Load index.html?test to run a browser smoke test with no dependencies.
if (location.search === '?test') (async () => {
  const assert = (ok, name) => { if (!ok) throw Error(name); };
  const click = (area, text) => Array.from(document.querySelectorAll(area+' button')).find(b=>b.textContent===text).click();
  try {
    assert(theme==='Vanilla' && !packs.Alternative,'default pack');
    await switchTheme('Alternative');
    assert($('article').dataset.pack==='Alternative','optional theme');
    for (const view of Object.values(library).flat()) {
      $('#view').value=view; $('#view').dispatchEvent(new Event('change'));
      for(const style of ['Alternative','Vanilla','Compare']) {
        await switchTheme(style);
        assert(document.querySelectorAll('.sim').length === (style==='Compare'?2:1),view);
      }
    }
    choose('Inputs','Vanilla');
    const field = $('[data-sample="text"]');
    field.value='Alpha';field.dispatchEvent(new Event('input'));
    await switchTheme('Alternative');
    assert($('[data-sample="text"]').value==='Alpha','preserve samples');
    choose('Palette','Compare');
    const color = document.querySelector("input[type=color]");
    color.value='#123456'; color.oninput();
    assert(document.querySelector("textarea").value.includes('0x123456'),'palette export');
    choose('Settings','Compare');
    click('.sim','+');
    assert([...document.querySelectorAll('[aria-label="Visible at the edge"]')].every(n=>n.value==='26'),'sync');
    assert($('.choices .edited') && !$('.revert').hidden,'dirty tab');
    $('.revert').click();
    assert($('.revert').hidden && $('[aria-label="Visible at the edge"]').value==='25','revert tab');
    click('.sim','+');
    click('footer','Apply');
    click('.sim','+');
    click('footer','Cancel');
    click('article','Reopen Settings');
    assert($('.step input').value==='26','cancel');
    click('footer','Show fewer settings');
    assert(!$('[aria-label="No size limits"]'),'basic');
    click('footer','Show all settings');
    assert($('[aria-label="No size limits"]'),'advanced');
    const input = $('footer input');
    input.value = 'Timestamps'; input.oninput();
    assert(document.querySelectorAll('.row').length === 2,'search');
    click('.choices','Desktop');
    assert($('.row select'),'dropdown');
    reset();
    choose('Settings','Vanilla');
    const panel = getComputedStyle($('.sim')).backgroundColor;
    for(const selector of ['.strip','.subtabs']){
      const bar = $(selector);
      const activeTab = getComputedStyle(bar.querySelector('button.on'));
      assert(activeTab.backgroundColor === panel && activeTab.boxShadow === 'none',selector+' selection');
      assert(activeTab.color !== getComputedStyle(bar.querySelector('button:not(.on)')).color,selector+' contrast');
      assert(activeTab.borderTopColor === getComputedStyle(bar).borderBottomColor && getComputedStyle(bar).borderBottomWidth === '1px',selector+' divider');
    }
    assert($('.strip').getBoundingClientRect().bottom === $('.subtabs').getBoundingClientRect().top,'joined tabs');
    document.title = 'PASS';
    document.querySelector('header span').textContent = 'PASS · browser checks';
  } catch(error) {
    document.querySelector('header span').textContent = document.title = 'FAILED ' + error.message;
    throw error;
  }
})();
