// BookMyCab — Global JS

// ─── Toastr config ───
toastr.options = { positionClass: 'toast-top-right', timeOut: 4000, progressBar: true, closeButton: true };

// ─── Auto-hide alerts ───
$(function () {
    setTimeout(function () { $('.alert.alert-dismissible').fadeOut(500); }, 5000);
});

// ─── Confirm delete ───
$(document).on('submit', 'form:has(.confirm-delete)', function (e) {
    if (!confirm('Are you sure you want to delete this item?')) e.preventDefault();
});

// ─── Anti-forgery token for AJAX ───
$.ajaxSetup({
    beforeSend: function (xhr, settings) {
        if (settings.type === 'POST') {
            xhr.setRequestHeader('RequestVerificationToken',
                $('input[name="__RequestVerificationToken"]').val());
        }
    }
});

// ─── Page Loader ───
window.addEventListener('load', function () {
    var loader = document.getElementById('page-loader');
    if (!loader) return;
    setTimeout(function () {
        loader.classList.add('hidden');
        setTimeout(function () { if (loader.parentNode) loader.parentNode.removeChild(loader); }, 500);
    }, 600);
});

// ─── Navbar scroll shrink ───
(function () {
    var navbar = document.querySelector('.bmc-navbar');
    if (!navbar) return;
    function onScroll() { navbar.classList.toggle('scrolled', window.scrollY > 60); }
    window.addEventListener('scroll', onScroll, { passive: true });
    onScroll();
})();

// ─── Scroll Reveal (IntersectionObserver) ───
(function () {
    var els = document.querySelectorAll('.reveal, .reveal-left, .reveal-right, .reveal-scale');
    if (!els.length || !window.IntersectionObserver) {
        els.forEach(function (el) { el.classList.add('visible'); });
        return;
    }
    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (entry.isIntersecting) {
                entry.target.classList.add('visible');
                observer.unobserve(entry.target);
            }
        });
    }, { threshold: 0.1, rootMargin: '0px 0px -48px 0px' });
    els.forEach(function (el) { observer.observe(el); });
})();

// ─── Counter animation ───
(function () {
    function runCounter(el) {
        var target = parseInt(el.getAttribute('data-target'), 10);
        var suffix = el.getAttribute('data-suffix') || '';
        var duration = 1600;
        var start = null;
        function step(ts) {
            if (!start) start = ts;
            var progress = Math.min((ts - start) / duration, 1);
            var eased = 1 - Math.pow(1 - progress, 3);
            el.textContent = Math.floor(eased * target).toLocaleString() + suffix;
            if (progress < 1) requestAnimationFrame(step);
        }
        requestAnimationFrame(step);
    }
    var counters = document.querySelectorAll('.stat-number[data-target]');
    if (!counters.length || !window.IntersectionObserver) return;
    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (entry.isIntersecting) {
                runCounter(entry.target);
                observer.unobserve(entry.target);
            }
        });
    }, { threshold: 0.5 });
    counters.forEach(function (el) { observer.observe(el); });
})();

// ─── Scroll to Top ───
(function () {
    var btn = document.getElementById('scrollTop');
    if (!btn) return;
    window.addEventListener('scroll', function () {
        btn.classList.toggle('visible', window.scrollY > 320);
    }, { passive: true });
    btn.addEventListener('click', function () {
        window.scrollTo({ top: 0, behavior: 'smooth' });
    });
})();

// ─── T&C Sidebar active link on scroll ───
(function () {
    var links = Array.from(document.querySelectorAll('.toc-link[href^="#"]'));
    if (!links.length) return;
    var sections = links.map(function (l) { return document.querySelector(l.getAttribute('href')); });
    window.addEventListener('scroll', function () {
        var scrollY = window.scrollY + 100;
        var current = '';
        sections.forEach(function (s) { if (s && s.offsetTop <= scrollY) current = '#' + s.id; });
        links.forEach(function (l) { l.classList.toggle('active', l.getAttribute('href') === current); });
    }, { passive: true });
})();

// ─── FAQ category filter ───
$(document).on('click', '.faq-filter .btn', function () {
    $('.faq-filter .btn').removeClass('active');
    $(this).addClass('active');
    var cat = $(this).data('category');
    if (cat === 'all') {
        $('.faq-item').show(200);
    } else {
        $('.faq-item').hide(150).filter('[data-category="' + cat + '"]').show(200);
    }
});

// ─── FAQ search ───
$(document).on('input', '#faqSearch', function () {
    var q = $(this).val().toLowerCase().trim();
    if (!q) { $('.faq-item').show(150); return; }
    $('.faq-item').each(function () {
        var text = $(this).text().toLowerCase();
        $(this).toggle(text.indexOf(q) !== -1);
    });
    $('.faq-filter .btn').removeClass('active');
    $('.faq-filter .btn[data-category="all"]').addClass('active');
});

// ─── Track booking progress bar width ───
$(function () {
    var fill = document.getElementById('progressFill');
    if (!fill) return;
    var w = fill.getAttribute('data-width') || '0';
    setTimeout(function () { fill.style.width = w + '%'; }, 400);
});
