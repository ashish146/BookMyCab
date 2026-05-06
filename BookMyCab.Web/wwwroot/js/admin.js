// BookMyCab — Admin JS v2

$(function () {

    // ── Sidebar toggle ─────────────────────────────────────
    $('#sidebarToggle').on('click', function () {
        $('#adminSidebar').toggleClass('collapsed');
    });

    // ── DataTables default init ────────────────────────────
    if ($.fn.DataTable) {
        $('.admin-table:not(.dataTable)').each(function () {
            if (!$.fn.DataTable.isDataTable(this)) {
                var orderAttr  = $(this).data('order');
                var scrollYVal = $(this).data('scroll-y') || '';
                var opts = {
                    pageLength: 25,
                    order: Array.isArray(orderAttr) ? orderAttr : [],
                    language: {
                        search: '',
                        searchPlaceholder: 'Search...',
                        lengthMenu: 'Show _MENU_ entries',
                        info: 'Showing _START_–_END_ of _TOTAL_',
                        paginate: { previous: '‹', next: '›' }
                    },
                    scrollCollapse: true,
                    autoWidth: false
                };
                if (scrollYVal) {
                    opts.scrollY  = scrollYVal;
                    opts.paging   = false;
                }
                $(this).DataTable(opts);
            }
        });
    }

    // ── SweetAlert2 confirm-delete ─────────────────────────
    $(document).on('submit', 'form:has(.confirm-delete)', function (e) {
        e.preventDefault();
        var frm = this;
        Swal.fire({
            title: 'Delete this record?',
            text: 'This action cannot be undone.',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#ef4444',
            cancelButtonColor: '#6366f1',
            confirmButtonText: '<i class="bi bi-trash me-1"></i> Yes, delete',
            cancelButtonText: 'Cancel',
            reverseButtons: true,
            customClass: { popup: 'swal2-popup' }
        }).then(function (result) {
            if (result.isConfirmed) frm.submit();
        });
    });

    // ── SweetAlert2 confirm-block ──────────────────────────
    $(document).on('submit', 'form:has(.confirm-block)', function (e) {
        e.preventDefault();
        var frm = this;
        Swal.fire({
            title: 'Block this driver?',
            text: 'The driver will be suspended and unable to accept bookings.',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#ef4444',
            cancelButtonColor: '#6366f1',
            confirmButtonText: '<i class="bi bi-shield-x me-1"></i> Yes, block',
            cancelButtonText: 'Cancel',
            reverseButtons: true,
            customClass: { popup: 'swal2-popup' }
        }).then(function (result) {
            if (result.isConfirmed) frm.submit();
        });
    });

    // ── Toastr config ──────────────────────────────────────
    toastr.options = {
        positionClass: 'toast-top-right',
        timeOut: 4000,
        progressBar: true,
        closeButton: true,
        newestOnTop: true,
        preventDuplicates: true
    };

    // ── Auto-dismiss flash alerts ──────────────────────────
    setTimeout(function () {
        $('.flash-zone .alert.alert-dismissible').fadeOut(600, function () { $(this).remove(); });
    }, 5000);

    // ── Page loader on form submit ─────────────────────────
    $('form').not('[data-no-loader]').on('submit', function () {
        if (!$(this).find('.confirm-delete').length) {
            var self = this;
            setTimeout(function () {
                if (self.checkValidity && !self.checkValidity()) return;
                $('#pageLoader').addClass('show');
            }, 200);
        }
    });

    // ── KPI counter animation ──────────────────────────────
    $('.kpi-value[data-count]').each(function () {
        var $el = $(this);
        var target  = parseFloat($el.data('count'));
        var prefix  = $el.data('prefix') || '';
        var suffix  = $el.data('suffix') || '';
        var isFloat = ($el.data('float') === true || $el.data('float') === 'true');
        $({ n: 0 }).animate({ n: target }, {
            duration: 900,
            easing: 'swing',
            step: function () {
                var v = isFloat ? this.n.toFixed(1) : Math.floor(this.n).toLocaleString('en-IN');
                $el.text(prefix + v + suffix);
            },
            complete: function () {
                var v = isFloat ? target.toFixed(1) : target.toLocaleString('en-IN');
                $el.text(prefix + v + suffix);
            }
        });
    });

    // ── Popover & Tooltip init ─────────────────────────────
    document.querySelectorAll('[data-bs-toggle="popover"]').forEach(function (el) {
        new bootstrap.Popover(el);
    });
    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
        new bootstrap.Tooltip(el, { trigger: 'hover' });
    });

    // ── Notification dot helper ────────────────────────────
    window.updateNotifDot = function (id, count) {
        var dot = document.getElementById(id);
        if (!dot) return;
        if (count > 0) { dot.classList.add('show'); dot.title = count + ' unread'; }
        else { dot.classList.remove('show'); }
    };

});
