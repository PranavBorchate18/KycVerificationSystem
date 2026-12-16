(function () {
    // Mobile sidebar
    var toggle = document.getElementById('sidebarToggle'), sb = document.getElementById('sidebar');
    if (toggle && sb) toggle.addEventListener('click', function () { sb.classList.toggle('open'); });

    // Loading overlay for live API submissions
    var overlay = document.getElementById('loadingOverlay');
    document.querySelectorAll('form[data-loading="true"]').forEach(function (form) {
        form.addEventListener('submit', function (e) {
            var sub = e.submitter;
            if (sub && sub.dataset.noload === 'true') return;
            if (!form.checkValidity()) return;
            if (overlay) overlay.hidden = false;
        });
    });
    window.addEventListener('pageshow', function () { if (overlay) overlay.hidden = true; });

    // Dashboard card filter
    var grid = document.getElementById('docGrid');
    if (grid) {
        var cards = Array.prototype.slice.call(grid.querySelectorAll('.doc-card'));
        var search = document.getElementById('docSearch'), cat = 'all';
        var apply = function () {
            var q = (search && search.value || '').trim().toLowerCase();
            cards.forEach(function (c) {
                var ok = (cat === 'all' || c.dataset.cat === cat) && (!q || c.dataset.name.indexOf(q) >= 0);
                c.style.display = ok ? '' : 'none';
            });
        };
        if (search) search.addEventListener('input', apply);
        document.querySelectorAll('.chip').forEach(function (chip) {
            chip.addEventListener('click', function () {
                document.querySelectorAll('.chip').forEach(function (c) { c.classList.remove('active'); });
                chip.classList.add('active'); cat = chip.dataset.cat; apply();
            });
        });
    }
})();
