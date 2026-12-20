// Cloud Route Tech public site. Plain JavaScript, no dependencies, no inline handlers - the page's
// content security policy runs scripts from this file only (the page's JSON-LD block is data that
// browsers never run).
//
// It does what the design template's script did on the page: switch language without losing the
// reader's place, filter, search and pick stations on the map and the list, and send the contact
// form. Everything it needs is in the server-rendered markup (data-* attributes); without it the
// page still shows everything, and the form still posts.
(function () {
  'use strict';

  var SKY = '#2EA8E6';

  // ---- Language switch: go to the other language at the section being read. ----
  var sectionIds = ['about', 'washme', 'system', 'stations', 'partners', 'faq', 'contact'];

  function currentSection() {
    var line = window.innerHeight * 0.3;
    var found = '';
    sectionIds.forEach(function (id) {
      var el = document.getElementById(id);
      if (el && el.getBoundingClientRect().top <= line) { found = id; }
    });
    return found;
  }

  document.querySelectorAll('[data-lang-switch]').forEach(function (button) {
    button.addEventListener('click', function (event) {
      event.preventDefault();
      var section = currentSection();
      window.location.href = button.getAttribute('data-lang-switch') + (section ? '#' + section : '');
    });
  });

  // ---- Stations: filter chips, search, pick on the map or in the list. ----
  var root = document.querySelector('[data-stations]');
  if (root) {
    var rows = Array.prototype.slice.call(root.querySelectorAll('[data-row]'));
    var chips = Array.prototype.slice.call(root.querySelectorAll('[data-filter-chip]'));
    var search = root.querySelector('[data-station-search]');
    var empty = root.querySelector('[data-stations-empty]');
    var detail = root.querySelector('[data-detail]');
    var state = { filter: 'all', query: '', selected: rows.length ? rows[0].getAttribute('data-pick') : null };

    var pins = {};
    root.querySelectorAll('[data-pin]').forEach(function (pin) {
      pins[pin.getAttribute('data-pin')] = {
        ripple: pin.querySelector('[data-pin-ripple]'),
        dot: pin.querySelector('[data-pin-dot]'),
        label: pin.querySelector('[data-pin-label]')
      };
    });

    var render = function () {
      var query = state.query.trim().toLowerCase();
      var visible = rows.filter(function (row) {
        if (state.filter !== 'all' && row.getAttribute('data-filter') !== state.filter) { return false; }
        return !query || row.getAttribute('data-search').indexOf(query) >= 0;
      });

      rows.forEach(function (row) {
        var on = row.getAttribute('data-pick') === state.selected;
        row.hidden = visible.indexOf(row) < 0;
        row.setAttribute('aria-pressed', on ? 'true' : 'false');
        row.style.background = on ? '#0E2A42' : 'transparent';
        var name = row.querySelector('[data-row-name]');
        if (name) { name.style.color = on ? row.getAttribute('data-color') : '#F2F6F9'; }
      });

      // Pins are never filtered out: the map always shows the whole network.
      Object.keys(pins).forEach(function (id) {
        var pin = pins[id];
        var on = id === state.selected;
        if (pin.ripple) { pin.ripple.hidden = !on; }
        if (pin.label) { pin.label.hidden = !on; }
        if (pin.dot) {
          pin.dot.style.width = on ? '18px' : '12px';
          pin.dot.style.height = on ? '18px' : '12px';
          pin.dot.style.opacity = on ? '1' : '0.9';
        }
      });

      if (empty) { empty.hidden = visible.length > 0; }

      // The details show the picked station, or the first one the filter leaves.
      var shown = visible.filter(function (row) { return row.getAttribute('data-pick') === state.selected; })[0] || visible[0] || null;
      if (detail) {
        detail.hidden = !shown;
        if (shown) {
          var color = shown.getAttribute('data-color');
          detail.style.borderTopColor = color;
          detail.querySelector('[data-detail-name]').textContent = shown.getAttribute('data-name');
          var status = detail.querySelector('[data-detail-status]');
          status.textContent = shown.getAttribute('data-status');
          status.style.color = color;
          detail.querySelector('[data-detail-place]').textContent = shown.getAttribute('data-place');
          detail.querySelector('[data-detail-info]').textContent = shown.getAttribute('data-info');
          var action = detail.querySelector('[data-detail-action]');
          action.setAttribute('href', shown.getAttribute('data-href'));
          action.style.background = color;
          detail.querySelector('[data-detail-action-text]').textContent = shown.getAttribute('data-action');
        }
      }

      chips.forEach(function (chip) {
        var on = chip.getAttribute('data-filter-chip') === state.filter;
        chip.setAttribute('aria-pressed', on ? 'true' : 'false');
        chip.style.background = on ? SKY : 'transparent';
        chip.style.color = on ? '#04121F' : '#D3E0EA';
      });
    };

    root.addEventListener('click', function (event) {
      var pick = event.target.closest('[data-pick]');
      if (pick && root.contains(pick)) {
        state.selected = pick.getAttribute('data-pick');
        render();
        return;
      }

      var chip = event.target.closest('[data-filter-chip]');
      if (chip && root.contains(chip)) {
        state.filter = chip.getAttribute('data-filter-chip');
        render();
      }
    });

    if (search) {
      search.addEventListener('input', function () {
        state.query = search.value;
        render();
      });
    }

    // The footer's governorate links filter the list, then the link scrolls to it.
    document.querySelectorAll('[data-filter-link]').forEach(function (link) {
      link.addEventListener('click', function () {
        state.filter = link.getAttribute('data-filter-link');
        render();
      });
    });

    render();
  }

  // ---- Contact form: send with fetch and answer in place. ----
  var form = document.querySelector('[data-contact-form]');
  if (form) {
    var status = form.querySelector('[data-contact-status]');
    var button = form.querySelector('button[type=submit]');
    var label = form.querySelector('[data-send-label]');
    var sendText = label ? label.textContent : '';

    var show = function (text, isError) {
      status.textContent = text;
      status.classList.toggle('is-error', !!isError);
      status.hidden = !text;
    };

    var clearErrors = function () {
      form.querySelectorAll('[data-error-for]').forEach(function (el) { el.hidden = true; el.textContent = ''; });
      form.querySelectorAll('[aria-invalid]').forEach(function (el) { el.removeAttribute('aria-invalid'); });
    };

    form.addEventListener('submit', function (event) {
      event.preventDefault();
      clearErrors();

      if (form.getAttribute('data-preview') === 'true') {
        show(form.getAttribute('data-preview-off'), true);
        return;
      }

      button.disabled = true;
      if (label) { label.textContent = form.getAttribute('data-sending'); }
      show('', false);

      fetch(form.getAttribute('action'), {
        method: 'POST',
        body: new FormData(form),
        headers: { 'Accept': 'application/json' },
        credentials: 'same-origin'
      }).then(function (response) {
        return response.json().catch(function () { return null; }).then(function (data) {
          if (response.ok && data && data.ok) {
            form.reset();
            show(data.message, false);
            return;
          }

          if (data && data.errors) {
            Object.keys(data.errors).forEach(function (field) {
              var slot = form.querySelector('[data-error-for="' + field + '"]');
              var input = form.querySelector('[name="' + field + '"]');
              if (slot) { slot.textContent = data.errors[field].join(' '); slot.hidden = false; }
              if (input) { input.setAttribute('aria-invalid', 'true'); }
            });
          }

          show((data && data.message) || form.getAttribute('data-failed'), true);
        });
      }).catch(function () {
        show(form.getAttribute('data-failed'), true);
      }).then(function () {
        button.disabled = false;
        if (label) { label.textContent = sendText; }
      });
    });
  }
})();
