// Zone Data
const zonesData = {
  "Zone 1 (Pelouse)": { price: 150, available: 200 },
  "Zone 2 (Tribune)": { price: 200, available: 150 },
  "Zone 4 (VIP)": { price: 400, available: 80 },
  "Zone 6 (VVIP)": { price: 700, available: 20 },
}

let selectedZone = null
let selectedQuantity = 1

// DOM Elements
const zoneButtons = document.querySelectorAll(".zone-btn")
const zoneItems = document.querySelectorAll(".zone-item")
const quantitySelect = document.getElementById("quantitySelect")
const reservationSummary = document.getElementById("reservationSummary")
const noSelectionMessage = document.getElementById("noSelectionMessage")
const selectedZoneName = document.getElementById("selectedZoneName")
const unitPrice = document.getElementById("unitPrice")
const totalPrice = document.getElementById("totalPrice")

// Initialize
document.addEventListener("DOMContentLoaded", () => {
  initializeZoneSelection()
  setupQuantityListener()
})

// Initialize Zone Selection
function initializeZoneSelection() {
  zoneButtons.forEach((btn) => {
    btn.addEventListener("click", (e) => {
      const zoneName = btn.dataset.zone
      selectZone(zoneName)
    })
  })

  zoneItems.forEach((item) => {
    item.addEventListener("click", (e) => {
      const zoneName = item.dataset.zone
      selectZone(zoneName)
    })
  })
}

// Select Zone Function
function selectZone(zoneName) {
  selectedZone = zoneName
  selectedQuantity = Number.parseInt(quantitySelect.value) || 1

  // Remove active class from all buttons and items
  zoneButtons.forEach((btn) => btn.classList.remove("active"))
  zoneItems.forEach((item) => item.classList.remove("active"))

  // Add active class to selected elements
  zoneButtons.forEach((btn) => {
    if (btn.dataset.zone === zoneName) {
      btn.classList.add("active")
    }
  })

  zoneItems.forEach((item) => {
    if (item.dataset.zone === zoneName) {
      item.classList.add("active")
    }
  })

  // Update reservation summary
  updateReservationSummary()
}

// Update Reservation Summary
function updateReservationSummary() {
  if (!selectedZone) {
    reservationSummary.style.display = "none"
    noSelectionMessage.style.display = "block"
    return
  }

  const zoneData = zonesData[selectedZone]
  if (!zoneData) return

  selectedZoneName.textContent = selectedZone
  unitPrice.textContent = `${zoneData.price} DH`

  const total = zoneData.price * selectedQuantity
  totalPrice.textContent = `${total} DH`

  reservationSummary.style.display = "block"
  noSelectionMessage.style.display = "none"
}

// Setup Quantity Listener
function setupQuantityListener() {
  quantitySelect.addEventListener("change", (e) => {
    selectedQuantity = Number.parseInt(e.target.value)
    if (selectedZone) {
      updateReservationSummary()
    }
  })
}

// Proceed to Payment
function proceedToPayment() {
  if (!selectedZone) {
    alert("Veuillez sélectionner une zone")
    return
  }

  const zoneData = zonesData[selectedZone]
  const total = zoneData.price * selectedQuantity

  // Show payment modal or redirect
  alert(`Passez au paiement:\nZone: ${selectedZone}\nQuantité: ${selectedQuantity}\nTotal: ${total} DH`)

  // In a real app, redirect to payment page:
  // window.location.href = `payment.html?zone=${encodeURIComponent(selectedZone)}&quantity=${selectedQuantity}&total=${total}`;
}
