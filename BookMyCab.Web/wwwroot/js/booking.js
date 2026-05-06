// BookMyCab — Booking Page JS (Leaflet + Fare Estimation + Coupon)

(function () {
    'use strict';

    // ─── Map Init ───
    const map = L.map('map').setView([28.6139, 77.2090], 12);
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        attribution: '© OpenStreetMap contributors'
    }).addTo(map);

    let pickupMarker = null, dropMarker = null, routeLine = null;
    let pickupCoords = null, dropCoords = null;

    const greenIcon = L.icon({ iconUrl: 'https://raw.githubusercontent.com/pointhi/leaflet-color-markers/master/img/marker-icon-2x-green.png', shadowUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-shadow.png', iconSize: [25, 41], iconAnchor: [12, 41] });
    const redIcon   = L.icon({ iconUrl: 'https://raw.githubusercontent.com/pointhi/leaflet-color-markers/master/img/marker-icon-2x-red.png',   shadowUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-shadow.png', iconSize: [25, 41], iconAnchor: [12, 41] });

    let clickMode = 'pickup';

    function updateMapStatus() {
        const pill = document.getElementById('mapStatusPill');
        const text = document.getElementById('mapStatusText');
        if (!pill || !text) return;
        if (!pickupCoords) {
            pill.className = 'map-status-pill';
            text.textContent = 'Set Pickup';
        } else if (!dropCoords) {
            pill.className = 'map-status-pill drop-mode';
            text.textContent = 'Set Drop';
        } else {
            pill.className = 'map-status-pill complete-mode';
            text.textContent = 'Route Ready';
        }
    }

    map.on('click', function (e) {
        const lat = e.latlng.lat, lng = e.latlng.lng;
        reverseGeocode(lat, lng, function (addr) {
            if (clickMode === 'pickup') {
                setPickup(lat, lng, addr);
                clickMode = 'drop';
            } else {
                setDrop(lat, lng, addr);
                clickMode = 'pickup';
            }
        });
    });

    function setPickup(lat, lng, addr) {
        pickupCoords = { lat, lng };
        $('#pickupInput').val(addr);
        $('#pickupLat').val(lat);
        $('#pickupLng').val(lng);
        if (pickupMarker) map.removeLayer(pickupMarker);
        pickupMarker = L.marker([lat, lng], { icon: greenIcon }).addTo(map).bindPopup('Pickup: ' + addr).openPopup();
        tryDrawRoute();
        updateMapStatus();
    }

    function setDrop(lat, lng, addr) {
        dropCoords = { lat, lng };
        $('#dropInput').val(addr);
        $('#dropLat').val(lat);
        $('#dropLng').val(lng);
        if (dropMarker) map.removeLayer(dropMarker);
        dropMarker = L.marker([lat, lng], { icon: redIcon }).addTo(map).bindPopup('Drop: ' + addr).openPopup();
        tryDrawRoute();
        updateMapStatus();
    }

    function reverseGeocode(lat, lng, cb) {
        fetch(`https://nominatim.openstreetmap.org/reverse?format=json&lat=${lat}&lon=${lng}`)
            .then(r => r.json())
            .then(d => cb(d.display_name || `${lat.toFixed(4)}, ${lng.toFixed(4)}`))
            .catch(() => cb(`${lat.toFixed(4)}, ${lng.toFixed(4)}`));
    }

    function geocode(query, cb) {
        fetch(`https://nominatim.openstreetmap.org/search?format=json&q=${encodeURIComponent(query)}&limit=5`)
            .then(r => r.json())
            .then(cb)
            .catch(() => cb([]));
    }

    function tryDrawRoute() {
        if (!pickupCoords || !dropCoords) return;
        if (routeLine) map.removeLayer(routeLine);
        const pts = [pickupCoords, dropCoords].map(c => [c.lat, c.lng]);
        routeLine = L.polyline(pts, { color: '#0d6efd', dashArray: '8 6', weight: 3 }).addTo(map);
        map.fitBounds(routeLine.getBounds(), { padding: [40, 40] });

        const dist = haversine(pickupCoords.lat, pickupCoords.lng, dropCoords.lat, dropCoords.lng);
        $('#estimatedDistance').val(dist.toFixed(2));
        updateFareEstimate(dist);
    }

    function haversine(lat1, lng1, lat2, lng2) {
        const R = 6371;
        const dLat = (lat2 - lat1) * Math.PI / 180;
        const dLng = (lng2 - lng1) * Math.PI / 180;
        const a = Math.sin(dLat / 2) ** 2 + Math.cos(lat1 * Math.PI / 180) * Math.cos(lat2 * Math.PI / 180) * Math.sin(dLng / 2) ** 2;
        return R * 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
    }

    // ─── Autocomplete ───
    function setupAutocomplete(inputId, suggestionsId, setter) {
        let timeout;
        $('#' + inputId).on('input', function () {
            const q = $(this).val().trim();
            if (q.length < 3) { $('#' + suggestionsId).empty(); return; }
            clearTimeout(timeout);
            timeout = setTimeout(() => {
                geocode(q, function (results) {
                    const $s = $('#' + suggestionsId).empty();
                    results.slice(0, 5).forEach(r => {
                        $('<button type="button" class="list-group-item list-group-item-action border-0 py-2">')
                            .text(r.display_name)
                            .on('click', function () {
                                setter(parseFloat(r.lat), parseFloat(r.lon), r.display_name);
                                $s.empty();
                            })
                            .appendTo($s);
                    });
                });
            }, 400);
        });
    }

    setupAutocomplete('pickupInput', 'pickupSuggestions', setPickup);
    setupAutocomplete('dropInput',   'dropSuggestions',   setDrop);

    $(document).on('click', function (e) {
        if (!$(e.target).closest('#pickupInput, #pickupSuggestions').length) $('#pickupSuggestions').empty();
        if (!$(e.target).closest('#dropInput, #dropSuggestions').length) $('#dropSuggestions').empty();
    });

    // ─── Fare Estimation (multi-select + per-cab AC) ───
    function isAcSelected() {
        return $('#isAcRequired').val() === 'true';
    }

    function isCabAc(cabId) {
        return $('label[for="cab_' + cabId + '"]').data('ac') === true || $('label[for="cab_' + cabId + '"]').data('ac') === 'true';
    }

    function updateFareEstimate(distKm) {
        const checkedIds = $('input[name="CabTypeIds"]:checked').map(function () { return $(this).val(); }).get();
        const rentalPkgId = $('#rentalPackageSelect').val() || null;

        const isRental = $('input[name="BookingType"]:checked').val() === 'Rental';

        if (!checkedIds.length && !rentalPkgId) {
            $('#fareBox').hide();
            return;
        }

        // For One-Way, require a route before showing fare
        if (!isRental && (!distKm || distKm <= 0)) {
            $('#fareBox').hide();
            return;
        }

        if (isRental && rentalPkgId) {
            const price = parseFloat($('#rentalPackageSelect option:selected').data('price')) || 0;
            const pkgName = $('#rentalPackageSelect option:selected').text().trim();
            const fare = isAcSelected() ? Math.round(price * 1.10 * 100) / 100 : price;
            const tax = Math.round(fare * 0.05 * 100) / 100;
            const grandTotal = Math.round((fare + tax) * 100) / 100;
            $('#estimatedFareInput').val(grandTotal.toFixed(2));
            $('#fareDisplay').text('₹' + Math.round(grandTotal).toLocaleString('en-IN'));

            const $table = $('<table class="fare-breakdown-table">');
            const $tbody = $('<tbody>');
            $tbody.append(
                $('<tr>').append(
                    $('<td>').text('1.'),
                    $('<td colspan="2">').html('<i class="bi bi-box-seam me-1"></i>' + pkgName),
                    $('<td>').text('₹' + Math.round(fare).toLocaleString('en-IN'))
                )
            );
            $tbody.append(
                $('<tr class="fare-separator-row">').append(
                    $('<td>'),
                    $('<td colspan="2">').html('<i class="bi bi-percent me-1"></i>GST (5%)'),
                    $('<td>').text('₹' + tax.toFixed(2))
                )
            );
            $tbody.append(
                $('<tr class="grand-total-row">').append(
                    $('<td>'),
                    $('<td colspan="2">').html('<i class="bi bi-star-fill me-1"></i>Grand Total'),
                    $('<td>').text('₹' + Math.round(grandTotal).toLocaleString('en-IN'))
                )
            );
            $table.append($tbody);
            $('#vehicleBreakdownList').empty().append($table);
            $('#fareBox').show();
            return;
        }

        if (!checkedIds.length) return;

        // Fetch fare for every checked cab type in parallel
        const promises = checkedIds.map(function (id) {
            return $.get('/Booking/EstimateFare', { cabTypeId: id, distanceKm: distKm || 0 });
        });

        $.when.apply($, promises).then(function () {
            // $.when with multiple calls: single call → direct result; multiple → array of result arrays
            const results = checkedIds.length === 1 ? [arguments[0]] : Array.from(arguments).map(a => a[0]);
            const dist = distKm || 0;
            const multi = checkedIds.length > 1;

            // Build tabular breakdown
            const $table = $('<table class="fare-breakdown-table">');
            const $thead = $('<thead>').append(
                $('<tr>').append(
                    $('<th>').text('#'),
                    $('<th>').text('Vehicle'),
                    $('<th>').text('Base Price + (Rate × KM)'),
                    $('<th>').text('Amount')
                )
            );
            $table.append($thead);
            const $tbody = $('<tbody>');

            let subtotal = 0;
            checkedIds.forEach(function (id, i) {
                let fare = parseFloat(results[i].fare);
                const cabIsAc = isCabAc(id);
                if (cabIsAc) fare = Math.round((fare + dist) * 100) / 100;
                subtotal += fare;
                const name = $('label[for="cab_' + id + '"] .cab-card-name').text().trim() || 'Vehicle';
                const perKm = parseFloat($('label[for="cab_' + id + '"]').data('per-km')) || 0;
                const baseFare = parseFloat($('label[for="cab_' + id + '"]').data('base-fare')) || 0;
                const effectiveRate = cabIsAc ? (perKm + 1) : perKm;
                const acTag = cabIsAc ? ' [AC]' : ' [Non-AC]';
                const calc = '₹' + baseFare + ' + (₹' + effectiveRate + '/km' + acTag + ' × ' + dist.toFixed(1) + ' km)';
                $tbody.append(
                    $('<tr>').append(
                        $('<td>').text((i + 1) + '.'),
                        $('<td>').html('<i class="bi bi-car-front me-1"></i>' + name),
                        $('<td>').text(calc),
                        $('<td>').text('₹' + Math.round(fare).toLocaleString('en-IN'))
                    )
                );
            });

            subtotal = Math.round(subtotal * 100) / 100;
            const tax = Math.round(subtotal * 0.05 * 100) / 100;
            const grandTotal = Math.round((subtotal + tax) * 100) / 100;

            // Subtotal row (only when multiple vehicles)
            if (multi) {
                $tbody.append(
                    $('<tr class="fare-separator-row">').append(
                        $('<td>'),
                        $('<td colspan="2">').html('<i class="bi bi-receipt me-1"></i>Subtotal'),
                        $('<td>').text('₹' + Math.round(subtotal).toLocaleString('en-IN'))
                    )
                );
            }

            // Distance row
            $tbody.append(
                $('<tr class="' + (multi ? '' : 'fare-separator-row') + '">').append(
                    $('<td>'),
                    $('<td colspan="2">').html('<i class="bi bi-signpost-2 me-1"></i>Distance'),
                    $('<td>').text(dist.toFixed(1) + ' km')
                )
            );

            // GST row
            $tbody.append(
                $('<tr>').append(
                    $('<td>'),
                    $('<td colspan="2">').html('<i class="bi bi-percent me-1"></i>GST (5%)'),
                    $('<td>').text('₹' + tax.toFixed(2))
                )
            );

            // Grand total row
            $tbody.append(
                $('<tr class="grand-total-row">').append(
                    $('<td>'),
                    $('<td colspan="2">').html('<i class="bi bi-star-fill me-1"></i>Grand Total'),
                    $('<td>').text('₹' + Math.round(grandTotal).toLocaleString('en-IN'))
                )
            );

            $table.append($tbody);
            $('#vehicleBreakdownList').empty().append($table);

            $('#estimatedFareInput').val(grandTotal.toFixed(2));
            $('#fareDisplay').text('₹' + Math.round(grandTotal).toLocaleString('en-IN'));
            $('#fareBox').show();
        });
    }

    // Re-estimate when any cab checkbox changes + show/hide per-cab AC pill
    $(document).on('change', '.cab-type-checkbox', function () {
        const cabId = $(this).val();
        const checked = $(this).is(':checked');
        $('#acPill_' + cabId).toggle(checked);
        if (!checked) {
            // Reset to Non-AC when deselected
            $('label[for="cab_' + cabId + '"]').data('ac', false);
            $('#acPill_' + cabId + ' .cab-ac-pill-btn[data-ac="false"]').addClass('active');
            $('#acPill_' + cabId + ' .cab-ac-pill-btn[data-ac="true"]').removeClass('active');
        }
        const dist = parseFloat($('#estimatedDistance').val()) || 0;
        updateFareEstimate(dist);
    });

    // ─── Per-Cab AC Pill Toggle ───
    $(document).on('click', '.cab-ac-pill-btn', function (e) {
        e.preventDefault();
        const cabId = $(this).data('cab-id');
        const isAc = $(this).data('ac') === true || $(this).data('ac') === 'true';
        $('#acPill_' + cabId + ' .cab-ac-pill-btn').removeClass('active');
        $(this).addClass('active');
        $('label[for="cab_' + cabId + '"]').data('ac', isAc);
        // Update card rate display
        const perKm = parseFloat($('label[for="cab_' + cabId + '"]').data('per-km')) || 0;
        $('label[for="cab_' + cabId + '"] .cab-card-rate').html('₹' + (isAc ? perKm + 1 : perKm) + '<small>/km</small>');
        const dist = parseFloat($('#estimatedDistance').val()) || 0;
        updateFareEstimate(dist);
    });

    // ─── Rental AC Toggle (global, rental only) ───
    $('.ac-toggle-btn').on('click', function () {
        $('.ac-toggle-btn').removeClass('active');
        $(this).addClass('active');
        const isAc = $(this).data('ac') === true || $(this).data('ac') === 'true';
        $('#isAcRequired').val(isAc ? 'true' : 'false');
        const dist = parseFloat($('#estimatedDistance').val()) || 0;
        if ($('#rentalPackageSelect').val()) updateFareEstimate(dist);
    });

    // ─── Rental Package toggle ───
    function updateBookingTypeUI() {
        const isRental = $('input[name="BookingType"]:checked').val() === 'Rental';
        $('#rentalPackageSection').toggle(isRental);
        $('#rentalAcSection').toggle(isRental);
        $('#dropSection').toggle(!isRental);
        if (isRental) {
            const pkgPrice = parseFloat($('#rentalPackageSelect option:selected').data('price')) || 0;
            if (pkgPrice) updateFareEstimate(0);
        }
    }

    $('input[name="BookingType"]').on('change', updateBookingTypeUI);
    $('#rentalPackageSelect').on('change', function () {
        updateFareEstimate(0);
    });

    updateBookingTypeUI();

    // ─── Coupon ───
    let appliedDiscount = 0;
    $('#applyCoupon').on('click', function () {
        const code = $('input[name="CouponCode"]').val().trim();
        const amount = parseFloat($('#estimatedFareInput').val()) || 0;
        if (!code || !amount) { toastr.warning('Enter a promo code and estimate a fare first.'); return; }

        $.ajax({
            url: '/Booking/ApplyCoupon',
            method: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ code, amount }),
            headers: { 'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val() },
            success: function (res) {
                if (res.success) {
                    appliedDiscount = res.discount;
                    $('#discountAmountInput').val(res.discount.toFixed(2));
                    $('#discountDisplay').text(res.discount.toFixed(2));
                    $('#discountRow').show();
                    toastr.success(res.message);
                } else {
                    toastr.error(res.message);
                }
            }
        });
    });

    // ─── Swap Locations ───
    document.getElementById('swapLocations')?.addEventListener('click', function () {
        const pickupInput = document.getElementById('pickupInput');
        const dropInput   = document.getElementById('dropInput');
        const pickupLatEl = document.getElementById('pickupLat');
        const pickupLngEl = document.getElementById('pickupLng');
        const dropLatEl   = document.getElementById('dropLat');
        const dropLngEl   = document.getElementById('dropLng');

        [pickupInput.value, dropInput.value] = [dropInput.value, pickupInput.value];

        const tmpLat = pickupLatEl.value, tmpLng = pickupLngEl.value;
        pickupLatEl.value = dropLatEl.value;
        pickupLngEl.value = dropLngEl.value;
        dropLatEl.value = tmpLat;
        dropLngEl.value = tmpLng;

        [pickupCoords, dropCoords] = [dropCoords, pickupCoords];

        if (pickupMarker) { map.removeLayer(pickupMarker); pickupMarker = null; }
        if (dropMarker)   { map.removeLayer(dropMarker);   dropMarker   = null; }
        if (routeLine)    { map.removeLayer(routeLine);    routeLine    = null; }

        if (pickupCoords) {
            pickupMarker = L.marker([pickupCoords.lat, pickupCoords.lng], { icon: greenIcon })
                .addTo(map).bindPopup('Pickup: ' + pickupInput.value);
        }
        if (dropCoords) {
            dropMarker = L.marker([dropCoords.lat, dropCoords.lng], { icon: redIcon })
                .addTo(map).bindPopup('Drop: ' + dropInput.value);
        }
        if (pickupCoords && dropCoords) tryDrawRoute();
        updateMapStatus();

        this.classList.add('spin');
        setTimeout(() => this.classList.remove('spin'), 400);
    });

    // ─── Form submit validation ───
    $('#bookingForm').on('submit', function (e) {
        const lat = parseFloat($('#pickupLat').val());
        const lng = parseFloat($('#pickupLng').val());
        if (!lat || !lng) {
            e.preventDefault();
            toastr.error('Please select a pickup location on the map or use the search box.');
            return false;
        }
        const checkedCount = $('input[name="CabTypeIds"]:checked').length;
        if (!checkedCount) {
            e.preventDefault();
            $('#cabTypeError').text('Please select at least one cab type.');
            toastr.error('Please select at least one cab type.');
            return false;
        }
        $('#cabTypeError').text('');
        if (!$('#estimatedFareInput').val() || parseFloat($('#estimatedFareInput').val()) <= 0) {
            e.preventDefault();
            toastr.error('Could not calculate fare. Please fill in the locations and select a cab type.');
            return false;
        }
        // Clear passenger fields if not booking for someone else (prevents browser autofill leaking through)
        if (!$('#bookForOtherToggle').is(':checked')) {
            $('#passengerDetailsSection').find('input').val('');
        }
        // Populate CabAcFlags in same order as checked CabTypeIds
        $('#cabAcFlagsContainer').empty();
        $('input[name="CabTypeIds"]:checked').each(function () {
            const cabId = $(this).val();
            const acVal = isCabAc(cabId) ? 'true' : 'false';
            $('#cabAcFlagsContainer').append(
                $('<input type="hidden" name="CabAcFlags">').val(acVal)
            );
        });
    });

})();
