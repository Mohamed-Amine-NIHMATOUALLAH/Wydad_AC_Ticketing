// Menu hamburger functionality
document.addEventListener('DOMContentLoaded', function () {
    const mobileMenuToggle = document.getElementById('mobileMenuToggle');
    const navMenu = document.getElementById('navMenu');
    const navAuth = document.getElementById('navAuth');
    const body = document.body;

    function openMenu() {
        navMenu.classList.add('active');
        navAuth.classList.add('active');
        mobileMenuToggle.innerHTML = '<i class="fas fa-times"></i>';
        body.classList.add('menu-open');
        body.style.overflow = 'hidden';
    }

    function closeMenu() {
        navMenu.classList.remove('active');
        navAuth.classList.remove('active');
        mobileMenuToggle.innerHTML = '<i class="fas fa-bars"></i>';
        body.classList.remove('menu-open');
        body.style.overflow = 'auto';
    }

    mobileMenuToggle.addEventListener('click', function (e) {
        e.stopPropagation();
        const isMenuOpen = navMenu.classList.contains('active');

        if (isMenuOpen) {
            closeMenu();
        } else {
            openMenu();
        }
    });

    document.querySelectorAll('.nav-link, .nav-login, .nav-signup').forEach(link => {
        link.addEventListener('click', function () {
            if (window.innerWidth <= 768) {
                closeMenu();
            }
        });
    });

    document.addEventListener('click', function (e) {
        if (navMenu.classList.contains('active')) {
            if (!navMenu.contains(e.target) &&
                !navAuth.contains(e.target) &&
                !mobileMenuToggle.contains(e.target)) {
                closeMenu();
            }
        }
    });

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && navMenu.classList.contains('active')) {
            closeMenu();
        }
    });

    let resizeTimer;
    window.addEventListener('resize', function () {
        clearTimeout(resizeTimer);
        resizeTimer = setTimeout(function () {
            if (window.innerWidth > 768) {
                closeMenu();
            }
        }, 250);
    });
});