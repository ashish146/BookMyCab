// BookMyCab — Booking Page JS (Leaflet + Fare Estimation + Coupon)

(function () {
    'use strict';

    // ─── Map Config (injected from appsettings via Create.cshtml) ───
    const mapCfg = window.bookingMapConfig || {
        countryCode: 'in', countryName: 'India',
        latMin: 6.5, latMax: 37.1, lngMin: 68.1, lngMax: 97.4
    };

    function isWithinCountry(lat, lng) {
        return lat >= mapCfg.latMin && lat <= mapCfg.latMax &&
               lng >= mapCfg.lngMin && lng <= mapCfg.lngMax;
    }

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
        if (!isWithinCountry(lat, lng)) {
            toastr.warning('Please select a location within ' + mapCfg.countryName + '.');
            return;
        }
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
            .then(d => {
                const countryCode = (d.address && d.address.country_code) || '';
                if (countryCode && countryCode.toLowerCase() !== mapCfg.countryCode.toLowerCase()) {
                    toastr.warning('Only locations within ' + mapCfg.countryName + ' are allowed.');
                    return;
                }
                cb(d.display_name || `${lat.toFixed(4)}, ${lng.toFixed(4)}`);
            })
            .catch(() => cb(`${lat.toFixed(4)}, ${lng.toFixed(4)}`));
    }

    function geocode(query, cb) {
        fetch(`https://nominatim.openstreetmap.org/search?format=json&q=${encodeURIComponent(query)}&limit=5&countrycodes=${mapCfg.countryCode}`)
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

    // Auto-geocode pre-filled addresses passed from the home page quick search
    function geocodePreFilled(inputId, latId, setter) {
        const addr = $('#' + inputId).val().trim();
        if (addr && !$('#' + latId).val()) {
            geocode(addr, function (results) {
                if (results.length > 0) {
                    const r = results[0];
                    setter(parseFloat(r.lat), parseFloat(r.lon), r.display_name);
                }
            });
        }
    }
    geocodePreFilled('pickupInput', 'pickupLat', setPickup);
    geocodePreFilled('dropInput',   'dropLat',   setDrop);

    $(document).on('click', function (e) {
        if (!$(e.target).closest('#pickupInput, #pickupSuggestions').length) $('#pickupSuggestions').empty();
        if (!$(e.target).closest('#dropInput, #dropSuggestions').length) $('#dropSuggestions').empty();
    });

    // ─── Cab Quantity State ───
    const cabQty = {}; // { cabId: { nonAc: N, ac: N } }

    function getSelections() {
        const sels = [];
        Object.keys(cabQty).forEach(function (id) {
            const q = cabQty[id];
            if (q.nonAc > 0) sels.push({ cabId: id, isAc: false, qty: q.nonAc });
            if (q.ac > 0)    sels.push({ cabId: id, isAc: true,  qty: q.ac });
        });
        return sels;
    }

    function totalSelectedQty() {
        return getSelections().reduce(function (s, x) { return s + x.qty; }, 0);
    }

    // ─── Fare Estimation (multi-select + per-cab qty AC) ───
    function isAcSelected() {
        return $('#isAcRequired').val() === 'true';
    }

    function updateFareEstimate(distKm) {
        const selections = getSelections();
        const rentalPkgId = $('#rentalPackageSelect').val() || null;
        const isRental = $('input[name="BookingType"]:checked').val() === 'Rental';

        if (!selections.length && !rentalPkgId) {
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
            tryAutoApplyCoupon();
            return;
        }

        if (!selections.length) return;

        // Fetch fare once per unique cab type
        const uniqueIds = [];
        selections.forEach(function (s) {
            if (uniqueIds.indexOf(s.cabId) === -1) uniqueIds.push(s.cabId);
        });
        const promises = uniqueIds.map(function (id) {
            return $.get('/Booking/EstimateFare', { cabTypeId: id, distanceKm: distKm || 0 });
        });

        $.when.apply($, promises).then(function () {
            const rawResults = uniqueIds.length === 1 ? [arguments[0]] : Array.from(arguments).map(function (a) { return a[0]; });
            const fareById = {};
            uniqueIds.forEach(function (id, i) { fareById[id] = parseFloat(rawResults[i].fare); });

            const dist = distKm || 0;
            const multi = selections.length > 1;

            const $table = $('<table class="fare-breakdown-table">');
            const $thead = $('<thead>').append(
                $('<tr>').append(
                    $('<th>').text('#'),
                    $('<th>').text('Vehicle'),
                    $('<th>').text('Base + (Rate × KM)'),
                    $('<th>').text('Amount')
                )
            );
            $table.append($thead);
            const $tbody = $('<tbody>');

            let subtotal = 0;
            selections.forEach(function (s, i) {
                let unitFare = fareById[s.cabId];
                if (s.isAc) unitFare = Math.round(unitFare * 1.10 * 100) / 100;
                const rowFare = Math.round(unitFare * s.qty * 100) / 100;
                subtotal += rowFare;

                const name = $('label[for="cab_' + s.cabId + '"] .cab-card-name').text().trim() || 'Vehicle';
                const perKm = parseFloat($('label[for="cab_' + s.cabId + '"]').data('per-km')) || 0;
                const baseFare = parseFloat($('label[for="cab_' + s.cabId + '"]').data('base-fare')) || 0;
                const effectiveRate = s.isAc ? Math.round(perKm * 1.10 * 100) / 100 : perKm;
                const acTag = s.isAc ? ' [AC]' : ' [Non-AC]';
                const qtyLabel = s.qty > 1 ? ' ×' + s.qty : '';
                const calc = '₹' + baseFare + ' + (₹' + effectiveRate + '/km' + acTag + ' × ' + dist.toFixed(1) + ' km)' + (s.qty > 1 ? ' ×' + s.qty : '');

                $tbody.append(
                    $('<tr>').append(
                        $('<td>').text((i + 1) + '.'),
                        $('<td>').html('<i class="bi bi-car-front me-1"></i>' + name + qtyLabel),
                        $('<td>').text(calc),
                        $('<td>').text('₹' + Math.round(rowFare).toLocaleString('en-IN'))
                    )
                );
            });

            subtotal = Math.round(subtotal * 100) / 100;
            const tax = Math.round(subtotal * 0.05 * 100) / 100;
            const grandTotal = Math.round((subtotal + tax) * 100) / 100;

            if (multi) {
                $tbody.append(
                    $('<tr class="fare-separator-row">').append(
                        $('<td>'),
                        $('<td colspan="2">').html('<i class="bi bi-receipt me-1"></i>Subtotal'),
                        $('<td>').text('₹' + Math.round(subtotal).toLocaleString('en-IN'))
                    )
                );
            }

            $tbody.append(
                $('<tr class="' + (multi ? '' : 'fare-separator-row') + '">').append(
                    $('<td>'),
                    $('<td colspan="2">').html('<i class="bi bi-signpost-2 me-1"></i>Distance'),
                    $('<td>').text(dist.toFixed(1) + ' km')
                )
            );
            $tbody.append(
                $('<tr>').append(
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
            $('#estimatedFareInput').val(grandTotal.toFixed(2));
            $('#fareDisplay').text('₹' + Math.round(grandTotal).toLocaleString('en-IN'));
            $('#fareBox').show();
            tryAutoApplyCoupon();
        });
    }

    // Re-estimate when any cab checkbox changes + show/hide qty panel
    $(document).on('change', '.cab-type-checkbox', function () {
        const cabId = $(this).val();
        const checked = $(this).is(':checked');
        if (checked) {
            cabQty[cabId] = { nonAc: 1, ac: 0 };
            $('#qty_' + cabId + '_0').text(1).addClass('has-qty');
            $('#qty_' + cabId + '_1').text(0).removeClass('has-qty');
        } else {
            delete cabQty[cabId];
            $('#qty_' + cabId + '_0').text(0).removeClass('has-qty');
            $('#qty_' + cabId + '_1').text(0).removeClass('has-qty');
        }
        $('#qtyPanel_' + cabId).toggle(checked);
        const dist = parseFloat($('#estimatedDistance').val()) || 0;
        updateFareEstimate(dist);
    });

    // ─── Per-Cab Quantity Buttons ───
    $(document).on('click', '.qty-btn', function (e) {
        e.preventDefault();
        const cabId = String($(this).data('cab-id'));
        const isAc = $(this).data('ac') === true || $(this).data('ac') === 'true';
        const action = $(this).data('action');
        if (!cabQty[cabId]) return;

        const key = isAc ? 'ac' : 'nonAc';
        const spanId = '#qty_' + cabId + '_' + (isAc ? '1' : '0');

        if (action === 'inc') {
            cabQty[cabId][key]++;
        } else {
            cabQty[cabId][key] = Math.max(0, cabQty[cabId][key] - 1);
        }

        // Deselect card if both quantities reach 0
        if (cabQty[cabId].nonAc === 0 && cabQty[cabId].ac === 0) {
            $('#cab_' + cabId).prop('checked', false);
            delete cabQty[cabId];
            $('#qtyPanel_' + cabId).hide();
            $('#qty_' + cabId + '_0').text(0).removeClass('has-qty');
            $('#qty_' + cabId + '_1').text(0).removeClass('has-qty');
        } else {
            const val = cabQty[cabId] ? cabQty[cabId][key] : 0;
            $(spanId).text(val);
            if (val > 0) $(spanId).addClass('has-qty'); else $(spanId).removeClass('has-qty');
        }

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
    let autoCouponApplied = false;

    function doApplyCoupon(code, amount, silent) {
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
                    appliedDiscount = 0;
                    $('#discountAmountInput').val(0);
                    $('#discountRow').hide();
                    if (!silent) toastr.error(res.message);
                    else {
                        // Show inline message under coupon input for auto-apply failures
                        $('#couponMsg').html('<span class="text-danger"><i class="bi bi-x-circle me-1"></i>' + res.message + '</span>');
                    }
                }
            }
        });
    }

    $('#applyCoupon').on('click', function () {
        const code = $('input[name="CouponCode"]').val().trim();
        const amount = parseFloat($('#estimatedFareInput').val()) || 0;
        if (!code || !amount) { toastr.warning('Enter a promo code and estimate a fare first.'); return; }
        $('#couponMsg').html('');
        doApplyCoupon(code, amount, false);
    });

    // Auto-apply coupon from URL when fare first becomes available
    function tryAutoApplyCoupon() {
        if (autoCouponApplied || !window.autoCouponCode) return;
        const amount = parseFloat($('#estimatedFareInput').val()) || 0;
        if (!amount) return;
        autoCouponApplied = true;
        doApplyCoupon(window.autoCouponCode, amount, true);
    }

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
        if (!totalSelectedQty()) {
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
        // Uncheck all cab cards so their values don't double-submit
        $('.cab-type-checkbox').prop('checked', false);
        // Generate CabTypeIds + CabAcFlags from qty state, expanding by quantity
        $('#cabAcFlagsContainer').empty();
        getSelections().forEach(function (s) {
            for (let i = 0; i < s.qty; i++) {
                $('<input type="hidden" name="CabTypeIds">').val(s.cabId).appendTo('#cabAcFlagsContainer');
                $('<input type="hidden" name="CabAcFlags">').val(s.isAc ? 'true' : 'false').appendTo('#cabAcFlagsContainer');
            }
        });
    });

})();
