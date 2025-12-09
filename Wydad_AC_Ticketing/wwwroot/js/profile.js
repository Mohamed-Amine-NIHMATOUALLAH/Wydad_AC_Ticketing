// Profile Page JavaScript - With data preservation
document.addEventListener('DOMContentLoaded', function () {
    console.log('Initializing profile page...');

    // Tab Switching
    const navItems = document.querySelectorAll('.nav-item');
    const contentTabs = document.querySelectorAll('.content-tab');

    function switchTab(tabName) {
        console.log('Switching to tab:', tabName);

        // Sauvegarder les données du formulaire actuel avant de changer
        saveFormData();

        // Remove active class from all nav items and tabs
        navItems.forEach(nav => nav.classList.remove('active'));
        contentTabs.forEach(tab => tab.classList.remove('active'));

        // Add active class to target nav item
        const targetNav = document.querySelector(`.nav-item[data-tab="${tabName}"]`);
        if (targetNav) {
            targetNav.classList.add('active');
        }

        // Show corresponding tab
        const targetTab = document.getElementById(tabName + '-tab');
        if (targetTab) {
            targetTab.classList.add('active');
        }

        // Update hidden field in both forms
        const hiddenFields = document.querySelectorAll('input[name="CurrentTab"]');
        hiddenFields.forEach(field => {
            field.value = tabName;
        });

        // Update URL hash
        window.location.hash = tabName;

        // Restaurer les données pour le nouvel onglet
        restoreFormData();
    }

    // Sauvegarder les données du formulaire
    function saveFormData() {
        const currentTab = document.querySelector('.content-tab.active');
        if (currentTab) {
            const form = currentTab.querySelector('form');
            if (form) {
                const formData = new FormData(form);
                const data = {};

                for (let [key, value] of formData.entries()) {
                    if (key !== 'PhotoFile' && key !== 'SupprimerPhoto' && key !== 'CurrentTab') {
                        data[key] = value;
                    }
                }

                sessionStorage.setItem('profileFormData', JSON.stringify(data));
                console.log('Form data saved:', data);
            }
        }
    }

    // Restaurer les données du formulaire
    function restoreFormData() {
        const savedData = sessionStorage.getItem('profileFormData');
        if (savedData) {
            const formData = JSON.parse(savedData);
            const currentTab = document.querySelector('.content-tab.active');

            if (currentTab) {
                const form = currentTab.querySelector('form');
                if (form) {
                    Object.keys(formData).forEach(key => {
                        const input = form.querySelector(`[name="${key}"]`);
                        if (input && input.type !== 'file') {
                            input.value = formData[key];
                        }
                    });
                    console.log('Form data restored:', formData);
                }
            }
        }
    }

    navItems.forEach(item => {
        item.addEventListener('click', function (e) {
            e.preventDefault();
            const tabName = this.getAttribute('data-tab');
            switchTab(tabName);
        });
    });

    // Photo Upload Preview with Validation
    const photoFileInput = document.getElementById('photoFile');
    const fileError = document.getElementById('fileError');
    const photoPreview = document.getElementById('photoPreview');
    const previewImage = document.getElementById('previewImage');

    if (photoFileInput) {
        photoFileInput.addEventListener('change', function (e) {
            const file = e.target.files[0];
            fileError.style.display = 'none';
            photoPreview.style.display = 'none';

            if (file) {
                // Validate file type
                const allowedTypes = ['image/jpeg', 'image/jpg', 'image/png', 'image/gif'];
                if (!allowedTypes.includes(file.type)) {
                    fileError.textContent = 'Type de fichier non autorisé. Utilisez JPG, PNG ou GIF.';
                    fileError.style.display = 'block';
                    this.value = '';
                    return;
                }

                // Validate file size (5MB)
                const maxSize = 5 * 1024 * 1024; // 5MB in bytes
                if (file.size > maxSize) {
                    fileError.textContent = 'Le fichier est trop volumineux. Taille maximum: 5MB.';
                    fileError.style.display = 'block';
                    this.value = '';
                    return;
                }

                // Create preview
                const reader = new FileReader();
                reader.onload = function (e) {
                    previewImage.src = e.target.result;
                    photoPreview.style.display = 'block';
                };
                reader.onerror = function () {
                    fileError.textContent = 'Erreur lors de la lecture du fichier.';
                    fileError.style.display = 'block';
                };
                reader.readAsDataURL(file);
            }
        });
    }

    // Handle delete photo checkbox
    const supprimerPhotoCheckbox = document.getElementById('supprimerPhoto');
    if (supprimerPhotoCheckbox) {
        supprimerPhotoCheckbox.addEventListener('change', function () {
            if (this.checked) {
                photoPreview.style.display = 'none';
                if (photoFileInput) {
                    photoFileInput.value = '';
                }
            }
        });
    }

    // Auto-dismiss alerts after 5 seconds
    const autoDismissAlerts = () => {
        const alerts = document.querySelectorAll('.alert');
        alerts.forEach(alert => {
            setTimeout(() => {
                if (alert.classList.contains('show')) {
                    const closeButton = alert.querySelector('.btn-close');
                    if (closeButton) {
                        closeButton.click();
                    }
                }
            }, 5000);
        });
    };

    autoDismissAlerts();

    // Prevent double form submission
    const forms = document.querySelectorAll('form');
    forms.forEach(form => {
        form.addEventListener('submit', function (e) {
            const submitButton = this.querySelector('button[type="submit"]');
            if (submitButton && !submitButton.disabled) {
                submitButton.disabled = true;
                const originalText = submitButton.innerHTML;
                submitButton.innerHTML = '<i class="fas fa-spinner fa-spin me-2"></i>Traitement en cours...';

                // Sauvegarder les données avant soumission
                saveFormData();

                // Re-enable button after 5 seconds in case of error
                setTimeout(() => {
                    if (submitButton.disabled) {
                        submitButton.disabled = false;
                        submitButton.innerHTML = originalText;
                    }
                }, 5000);
            }
        });
    });

    // Sauvegarder les données lors de la modification des champs
    const formInputs = document.querySelectorAll('input[type="text"], input[type="email"], input[type="tel"], input[type="date"]');
    formInputs.forEach(input => {
        input.addEventListener('input', saveFormData);
        input.addEventListener('change', saveFormData);
    });

    // Initialize based on URL hash or current tab
    const hash = window.location.hash;
    if (hash) {
        const tabName = hash.replace('#', '');
        if (tabName) {
            switchTab(tabName);
        }
    }

    // Restaurer les données au chargement
    restoreFormData();

    console.log('Profile page initialized successfully');
});