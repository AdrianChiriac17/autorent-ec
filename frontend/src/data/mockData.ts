import type { CarBodyShape } from '../components/CarSilhouette'

/**
 * TEMPORARY FRONTEND MOCK DATA
 * Derived directly from design/mockups/ to preview all customer and admin screens.
 * Auth (/login, /register) and Admin Users (/admin/users) use the real backend API;
 * these structures will be replaced one feature at a time as backend endpoints land.
 */

export type ExtraOptionName = 'Child seat' | 'Roof box' | 'Additional driver' | 'Prepaid full tank'

export type ExtraOptionSpec = {
  name: ExtraOptionName
  price: number
  per: 'day' | 'once'
}

export const EXTRA_OPTIONS: readonly ExtraOptionSpec[] = [
  { name: 'Child seat', price: 15, per: 'day' },
  { name: 'Roof box', price: 25, per: 'day' },
  { name: 'Additional driver', price: 50, per: 'once' },
  { name: 'Prepaid full tank', price: 300, per: 'once' },
]

export const EXTRA_OPTIONS_BY_NAME: Record<ExtraOptionName, ExtraOptionSpec> = {
  'Child seat': { name: 'Child seat', price: 15, per: 'day' },
  'Roof box': { name: 'Roof box', price: 25, per: 'day' },
  'Additional driver': { name: 'Additional driver', price: 50, per: 'once' },
  'Prepaid full tank': { name: 'Prepaid full tank', price: 300, per: 'once' },
}

export function formatLei(amount: number): string {
  return `${amount.toLocaleString('en-US')} lei`
}

export function formatDays(count: number): string {
  return `${count} ${count === 1 ? 'day' : 'days'}`
}

export function computeRentalDays(fromIso: string, toIso: string): number {
  const start = new Date(fromIso).getTime()
  const end = new Date(toIso).getTime()
  if (Number.isNaN(start) || Number.isNaN(end) || end <= start) {
    return 0
  }
  return Math.ceil((end - start) / 86_400_000)
}

export function extraCost(name: ExtraOptionName, days: number): number {
  const spec = EXTRA_OPTIONS_BY_NAME[name]
  return spec.per === 'day' ? spec.price * days : spec.price
}

export function formatShortDateTime(iso: string): string {
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) {
    return iso
  }
  return date.toLocaleString('en-GB', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  })
}

export function formatDateRangeCompact(fromIso: string, toIso: string): string {
  const a = new Date(fromIso)
  const b = new Date(toIso)
  if (Number.isNaN(a.getTime()) || Number.isNaN(b.getTime())) {
    return `${fromIso} to ${toIso}`
  }
  const sameMonth = a.getMonth() === b.getMonth() && a.getFullYear() === b.getFullYear()
  const startPart = sameMonth ? String(a.getDate()) : `${a.getDate()} ${a.toLocaleString('en-GB', { month: 'short' })}`
  const endPart = `${b.getDate()} ${b.toLocaleString('en-GB', { month: 'short' })}`
  return `${startPart} to ${endPart}`
}

export const DEFAULT_RENTAL_DATES = {
  from: '2026-12-12T10:00',
  to: '2026-12-15T10:00',
}

export type PickupLocationId = 'office' | 'airport' | 'delivery'

export type PickupLocationSpec = {
  id: PickupLocationId
  name: string
  description: string
  fee: number
}

export const PICKUP_LOCATIONS: readonly PickupLocationSpec[] = [
  { id: 'office', name: 'AutoRent office', description: 'Str. Unirii 1, Craiova. Open 08:00 to 20:00.', fee: 0 },
  {
    id: 'airport',
    name: 'Craiova International Airport',
    description: 'Calea Bucuresti 325. We wait at arrivals with your name.',
    fee: 50,
  },
  { id: 'delivery', name: 'Delivery in Craiova', description: 'We bring the cars to any address within the city.', fee: 80 },
]

export type CarTypeCategory = 'City car' | 'Family saloon' | 'SUV' | 'Estate'

export type MockFleetCar = {
  plate: string
  modelSlug: string
  modelName: string
  year: number
  vin: string
  dailyRate: number
  engine: string
  transmission: 'Manual' | 'Automatic'
  features: string[]
  featureBreakdown: { group: string; label: string; extraPerDay: number }[]
  freeForDefaultDates: boolean
  unavailableReason?: string
  busyRangesDec2026: readonly [number, number][] // [startDay, endDay) in Dec 2026 (10:00)
}

export type MockModelReview = {
  id: string
  stars: number
  author: string
  context: string
  comment: string
}

export type MockCarModel = {
  slug: string
  brand: string
  name: string
  year: number
  seats: number
  type: CarTypeCategory
  basePricePerDay: number
  rating: number
  reviewCount: number
  image?: string
  gallery?: readonly { src: string; alt: string }[]
  silhouette: CarBodyShape
  silhouetteColor: string
  gears: readonly ('Manual' | 'Automatic')[]
  engines: readonly string[]
  features: readonly string[]
  freeCount: number
  totalCount: number
  unavailableUntil?: string
  description: string
  fittedOptions: readonly { group: string; name: string; priceText: string }[]
  reviews: readonly MockModelReview[]
}

export const MOCK_MODELS: readonly MockCarModel[] = [
  {
    slug: 'dacia-sandero',
    brand: 'Dacia',
    name: 'Dacia Sandero',
    year: 2024,
    seats: 5,
    type: 'City car',
    basePricePerDay: 140,
    rating: 4.5,
    reviewCount: 22,
    silhouette: 'hatch',
    silhouetteColor: '#7b8a99',
    gears: ['Manual', 'Automatic'],
    engines: ['1.0 TCe 90 HP'],
    features: ['Navigation', 'Parking sensors'],
    freeCount: 2,
    totalCount: 3,
    description: 'Compact hatchback built for city errands and easy parking around Craiova.',
    fittedOptions: [
      { group: 'Engine', name: '1.0 TCe 90 HP', priceText: 'included' },
      { group: 'Gearbox', name: 'Manual', priceText: 'included' },
      { group: 'Gearbox', name: 'Automatic', priceText: '+ 25 lei a day' },
      { group: 'Comfort', name: 'Navigation', priceText: '+ 10 lei a day' },
      { group: 'Assistance', name: 'Parking sensors', priceText: '+ 5 lei a day' },
    ],
    reviews: [
      {
        id: 'sandero-1',
        stars: 5,
        author: 'Maria Radu',
        context: 'rented DJ 14 ARC in October',
        comment: 'Very easy to park near the university and frugal on fuel.',
      },
    ],
  },
  {
    slug: 'dacia-logan',
    brand: 'Dacia',
    name: 'Dacia Logan',
    year: 2024,
    seats: 5,
    type: 'Family saloon',
    basePricePerDay: 150,
    rating: 4.6,
    reviewCount: 18,
    image: '/img/logan.png',
    gallery: [
      { src: '/img/logan.png', alt: 'Silver Dacia Logan seen from the front right' },
      { src: '/img/logan-side.png', alt: 'Silver Dacia Logan side view' },
    ],
    silhouette: 'hatch',
    silhouetteColor: '#7b8a99',
    gears: ['Manual', 'Automatic'],
    engines: ['1.0 TCe 90 HP', '1.5 dCi 115 HP'],
    features: ['Heated seats', 'Navigation', 'Parking sensors', 'Rear camera'],
    freeCount: 3,
    totalCount: 4,
    description: 'Practical saloon with a large boot. A budget-friendly choice for city and highway driving.',
    fittedOptions: [
      { group: 'Engine', name: '1.0 TCe 90 HP', priceText: 'included' },
      { group: '', name: '1.5 dCi 115 HP', priceText: '+ 20 lei a day' },
      { group: 'Gearbox', name: 'Manual', priceText: 'included' },
      { group: '', name: 'Automatic', priceText: '+ 25 lei a day' },
      { group: 'Comfort', name: 'Heated seats, navigation', priceText: '+ 10 lei a day each' },
      { group: 'Assistance', name: 'Parking sensors, rear camera', priceText: '+ 5 and + 8 lei a day' },
    ],
    reviews: [
      {
        id: 'logan-1',
        stars: 5,
        author: 'Mihai Ionescu',
        context: 'rented DJ 02 ARC in October',
        comment: 'Huge boot, we fit four suitcases. The automatic made the drive to Bucharest easy. Picked it up at the airport with no waiting.',
      },
      {
        id: 'logan-2',
        stars: 4,
        author: 'Elena Dumitru',
        context: 'rented DJ 01 ARC in September',
        comment: 'Clean and economical. The manual one has no navigation, so bring a phone holder.',
      },
    ],
  },
  {
    slug: 'skoda-fabia',
    brand: 'Skoda',
    name: 'Skoda Fabia',
    year: 2023,
    seats: 5,
    type: 'City car',
    basePricePerDay: 170,
    rating: 4.4,
    reviewCount: 9,
    silhouette: 'hatch',
    silhouetteColor: '#3f6fa8',
    gears: ['Manual'],
    engines: ['1.5 TSI 150 HP'],
    features: ['Parking sensors', 'Rear camera'],
    freeCount: 2,
    totalCount: 2,
    description: 'Lively 1.5 TSI city hatchback with crisp handling and rear camera.',
    fittedOptions: [
      { group: 'Engine', name: '1.5 TSI 150 HP', priceText: 'included' },
      { group: 'Gearbox', name: 'Manual', priceText: 'included' },
      { group: 'Assistance', name: 'Rear camera', priceText: '+ 8 lei a day' },
    ],
    reviews: [
      {
        id: 'fabia-1',
        stars: 4,
        author: 'Andrei Vlad',
        context: 'rented DJ 19 ARC in August',
        comment: 'Punchy engine on the highway and smooth gearbox.',
      },
    ],
  },
  {
    slug: 'renault-clio',
    brand: 'Renault',
    name: 'Renault Clio',
    year: 2023,
    seats: 5,
    type: 'City car',
    basePricePerDay: 180,
    rating: 4.7,
    reviewCount: 31,
    silhouette: 'hatch',
    silhouetteColor: '#c2552d',
    gears: ['Manual', 'Automatic'],
    engines: ['1.0 TCe 90 HP'],
    features: ['Heated seats', 'Navigation', 'Parking sensors', 'Rear camera', 'Adaptive cruise control'],
    freeCount: 1,
    totalCount: 2,
    description: 'Nimble hatchback, easy to park and economical in town.',
    fittedOptions: [
      { group: 'Engine', name: '1.0 TCe 90 HP', priceText: 'included' },
      { group: 'Gearbox', name: 'Manual', priceText: 'included' },
      { group: '', name: 'Automatic', priceText: '+ 25 lei a day' },
      { group: 'Comfort', name: 'Navigation', priceText: '+ 10 lei a day' },
    ],
    reviews: [
      {
        id: 'clio-1',
        stars: 5,
        author: 'Ioana Stan',
        context: 'rented DJ 05 ARC in October',
        comment: 'Quiet cabin and very comfortable for weekend trips.',
      },
    ],
  },
  {
    slug: 'dacia-jogger',
    brand: 'Dacia',
    name: 'Dacia Jogger',
    year: 2024,
    seats: 7,
    type: 'Estate',
    basePricePerDay: 210,
    rating: 4.3,
    reviewCount: 12,
    silhouette: 'estate',
    silhouetteColor: '#5d6b4f',
    gears: ['Manual'],
    engines: ['1.0 TCe 90 HP'],
    features: ['Navigation', 'Parking sensors'],
    freeCount: 3,
    totalCount: 3,
    description: 'Seven-seat family estate with flexible luggage space for group travel.',
    fittedOptions: [
      { group: 'Engine', name: '1.0 TCe 90 HP', priceText: 'included' },
      { group: 'Gearbox', name: 'Manual', priceText: 'included' },
      { group: 'Comfort', name: 'Navigation', priceText: '+ 10 lei a day' },
    ],
    reviews: [],
  },
  {
    slug: 'dacia-duster',
    brand: 'Dacia',
    name: 'Dacia Duster',
    year: 2024,
    seats: 5,
    type: 'SUV',
    basePricePerDay: 220,
    rating: 4.8,
    reviewCount: 40,
    silhouette: 'suv',
    silhouetteColor: '#b9862b',
    gears: ['Manual', 'Automatic'],
    engines: ['1.0 TCe 90 HP', '1.5 dCi 115 HP'],
    features: ['Heated seats', 'Navigation', 'Parking sensors', 'Rear camera'],
    freeCount: 0,
    totalCount: 2,
    unavailableUntil: '16 Dec',
    description: 'Compact SUV with high ground clearance, comfortable on country roads.',
    fittedOptions: [
      { group: 'Engine', name: '1.0 TCe 90 HP', priceText: 'included' },
      { group: '', name: '1.5 dCi 115 HP', priceText: '+ 25 lei a day' },
      { group: 'Gearbox', name: 'Manual', priceText: 'included' },
      { group: '', name: 'Automatic', priceText: '+ 30 lei a day' },
    ],
    reviews: [
      {
        id: 'duster-1',
        stars: 5,
        author: 'Radu Marin',
        context: 'rented DJ 03 ARC in October',
        comment: 'Took us up to Rânca without breaking a sweat.',
      },
    ],
  },
  {
    slug: 'renault-captur',
    brand: 'Renault',
    name: 'Renault Captur',
    year: 2023,
    seats: 5,
    type: 'SUV',
    basePricePerDay: 230,
    rating: 4.5,
    reviewCount: 15,
    silhouette: 'suv',
    silhouetteColor: '#2f5d62',
    gears: ['Automatic'],
    engines: ['1.0 TCe 90 HP'],
    features: ['Heated seats', 'Navigation', 'Rear camera'],
    freeCount: 2,
    totalCount: 3,
    description: 'Elevated driving position with smooth automatic transmission for city and regional roads.',
    fittedOptions: [
      { group: 'Engine', name: '1.0 TCe 90 HP', priceText: 'included' },
      { group: 'Gearbox', name: 'Automatic', priceText: '+ 25 lei a day' },
    ],
    reviews: [],
  },
  {
    slug: 'volkswagen-golf-8',
    brand: 'Volkswagen',
    name: 'Volkswagen Golf 8',
    year: 2023,
    seats: 5,
    type: 'City car',
    basePricePerDay: 250,
    rating: 4.9,
    reviewCount: 27,
    image: '/img/golf8.png',
    gallery: [{ src: '/img/golf8.png', alt: 'Grey Volkswagen Golf 8' }],
    silhouette: 'hatch',
    silhouetteColor: '#3b4654',
    gears: ['Manual', 'Automatic'],
    engines: ['1.5 TSI 150 HP', '2.0 TDI 150 HP'],
    features: ['Heated seats', 'Navigation', 'Panoramic roof', 'Parking sensors', 'Rear camera', 'Adaptive cruise control'],
    freeCount: 1,
    totalCount: 2,
    description: 'Premium compact with a refined interior and modern driver assistance.',
    fittedOptions: [
      { group: 'Engine', name: '1.5 TSI 150 HP', priceText: 'included' },
      { group: '', name: '2.0 TDI 150 HP', priceText: '+ 20 lei a day' },
      { group: 'Gearbox', name: 'Automatic', priceText: '+ 30 lei a day' },
      { group: 'Comfort', name: 'Panoramic roof', priceText: '+ 25 lei a day' },
    ],
    reviews: [
      {
        id: 'golf-1',
        stars: 5,
        author: 'Ana Popescu',
        context: 'rented DJ 08 ARC in October',
        comment: 'Panoramic roof and adaptive cruise made the motorway effortless.',
      },
    ],
  },
  {
    slug: 'skoda-octavia-combi',
    brand: 'Skoda',
    name: 'Skoda Octavia Combi',
    year: 2024,
    seats: 5,
    type: 'Estate',
    basePricePerDay: 260,
    rating: 4.7,
    reviewCount: 19,
    silhouette: 'estate',
    silhouetteColor: '#3b4654',
    gears: ['Manual', 'Automatic'],
    engines: ['1.5 TSI 150 HP', '2.0 TDI 150 HP'],
    features: ['Heated seats', 'Navigation', 'Parking sensors', 'Rear camera', 'Adaptive cruise control'],
    freeCount: 2,
    totalCount: 2,
    description: 'Spacious estate car, ideal for families and long trips with luggage.',
    fittedOptions: [
      { group: 'Engine', name: '1.5 TSI 150 HP', priceText: 'included' },
      { group: '', name: '2.0 TDI 150 HP', priceText: '+ 20 lei a day' },
      { group: 'Gearbox', name: 'Automatic', priceText: '+ 30 lei a day' },
    ],
    reviews: [],
  },
]

export const MOCK_FLEET_CARS: readonly MockFleetCar[] = [
  {
    plate: 'DJ 01 ARC',
    modelSlug: 'dacia-logan',
    modelName: 'Dacia Logan',
    year: 2024,
    vin: 'UU1LOGAN024000001',
    dailyRate: 155,
    engine: '1.0 TCe 90 HP',
    transmission: 'Manual',
    features: ['1.0 TCe 90 HP', 'Manual', 'Parking sensors'],
    featureBreakdown: [
      { group: 'Engine', label: '1.0 TCe 90 HP, petrol', extraPerDay: 0 },
      { group: 'Gearbox', label: 'Manual', extraPerDay: 0 },
      { group: 'Assistance', label: 'Parking sensors', extraPerDay: 5 },
    ],
    freeForDefaultDates: true,
    busyRangesDec2026: [[7, 10]],
  },
  {
    plate: 'DJ 02 ARC',
    modelSlug: 'dacia-logan',
    modelName: 'Dacia Logan',
    year: 2024,
    vin: 'UU1LOGAN024000002',
    dailyRate: 223,
    engine: '1.5 dCi 115 HP',
    transmission: 'Automatic',
    features: ['1.5 dCi 115 HP', 'Automatic', 'Heated seats', 'Navigation', 'Rear camera'],
    featureBreakdown: [
      { group: 'Engine', label: '1.5 dCi 115 HP, diesel', extraPerDay: 20 },
      { group: 'Gearbox', label: 'Automatic', extraPerDay: 25 },
      { group: 'Comfort', label: 'Heated seats', extraPerDay: 10 },
      { group: '', label: 'Navigation', extraPerDay: 10 },
      { group: 'Assistance', label: 'Rear camera', extraPerDay: 8 },
    ],
    freeForDefaultDates: true,
    busyRangesDec2026: [
      [7, 10],
      [17, 21],
    ],
  },
  {
    plate: 'DJ 11 ARC',
    modelSlug: 'dacia-logan',
    modelName: 'Dacia Logan',
    year: 2024,
    vin: 'UU1LOGAN024000003',
    dailyRate: 185,
    engine: '1.0 TCe 90 HP',
    transmission: 'Automatic',
    features: ['1.0 TCe 90 HP', 'Automatic', 'Heated seats'],
    featureBreakdown: [
      { group: 'Engine', label: '1.0 TCe 90 HP, petrol', extraPerDay: 0 },
      { group: 'Gearbox', label: 'Automatic', extraPerDay: 25 },
      { group: 'Comfort', label: 'Heated seats', extraPerDay: 10 },
    ],
    freeForDefaultDates: false,
    unavailableReason: 'Out until Mon 14 Dec',
    busyRangesDec2026: [[9, 14]],
  },
  {
    plate: 'DJ 12 ARC',
    modelSlug: 'dacia-logan',
    modelName: 'Dacia Logan',
    year: 2024,
    vin: 'UU1LOGAN024000004',
    dailyRate: 185,
    engine: '1.5 dCi 115 HP',
    transmission: 'Manual',
    features: ['1.5 dCi 115 HP', 'Manual', 'Navigation', 'Parking sensors'],
    featureBreakdown: [
      { group: 'Engine', label: '1.5 dCi 115 HP, diesel', extraPerDay: 20 },
      { group: 'Gearbox', label: 'Manual', extraPerDay: 0 },
      { group: 'Comfort', label: 'Navigation', extraPerDay: 10 },
      { group: 'Assistance', label: 'Parking sensors', extraPerDay: 5 },
    ],
    freeForDefaultDates: true,
    busyRangesDec2026: [],
  },
  {
    plate: 'DJ 03 ARC',
    modelSlug: 'dacia-duster',
    modelName: 'Dacia Duster',
    year: 2024,
    vin: 'UU1DUSTR024000001',
    dailyRate: 265,
    engine: '1.5 dCi 115 HP',
    transmission: 'Manual',
    features: ['1.5 dCi 115 HP', 'Manual', 'Navigation', 'Rear camera'],
    featureBreakdown: [
      { group: 'Engine', label: '1.5 dCi 115 HP, diesel', extraPerDay: 25 },
      { group: 'Gearbox', label: 'Manual', extraPerDay: 0 },
      { group: 'Comfort', label: 'Navigation', extraPerDay: 12 },
      { group: 'Assistance', label: 'Rear camera', extraPerDay: 8 },
    ],
    freeForDefaultDates: false,
    unavailableReason: 'Out until Wed 16 Dec',
    busyRangesDec2026: [[10, 16]],
  },
  {
    plate: 'DJ 04 ARC',
    modelSlug: 'dacia-duster',
    modelName: 'Dacia Duster',
    year: 2024,
    vin: 'UU1DUSTR024000002',
    dailyRate: 265,
    engine: '1.0 TCe 90 HP',
    transmission: 'Automatic',
    features: ['1.0 TCe 90 HP', 'Automatic', 'Heated seats', 'Parking sensors'],
    featureBreakdown: [
      { group: 'Engine', label: '1.0 TCe 90 HP, petrol', extraPerDay: 0 },
      { group: 'Gearbox', label: 'Automatic', extraPerDay: 30 },
      { group: 'Comfort', label: 'Heated seats', extraPerDay: 10 },
      { group: 'Assistance', label: 'Parking sensors', extraPerDay: 5 },
    ],
    freeForDefaultDates: false,
    unavailableReason: 'Out until Wed 16 Dec',
    busyRangesDec2026: [[11, 16]],
  },
  {
    plate: 'DJ 05 ARC',
    modelSlug: 'renault-clio',
    modelName: 'Renault Clio',
    year: 2023,
    vin: 'VF1CLIO5023000001',
    dailyRate: 190,
    engine: '1.0 TCe 90 HP',
    transmission: 'Manual',
    features: ['1.0 TCe 90 HP', 'Manual', 'Navigation'],
    featureBreakdown: [
      { group: 'Engine', label: '1.0 TCe 90 HP, petrol', extraPerDay: 0 },
      { group: 'Gearbox', label: 'Manual', extraPerDay: 0 },
      { group: 'Comfort', label: 'Navigation', extraPerDay: 10 },
    ],
    freeForDefaultDates: true,
    busyRangesDec2026: [[17, 19]],
  },
  {
    plate: 'DJ 08 ARC',
    modelSlug: 'volkswagen-golf-8',
    modelName: 'Volkswagen Golf 8',
    year: 2023,
    vin: 'WVWGOLF8023000002',
    dailyRate: 370,
    engine: '2.0 TDI 150 HP',
    transmission: 'Automatic',
    features: ['2.0 TDI 150 HP', 'Automatic', 'Heated seats', 'Navigation', 'Panoramic roof', 'Adaptive cruise control'],
    featureBreakdown: [
      { group: 'Engine', label: '2.0 TDI 150 HP, diesel', extraPerDay: 20 },
      { group: 'Gearbox', label: 'Automatic', extraPerDay: 30 },
      { group: 'Comfort', label: 'Heated seats', extraPerDay: 15 },
      { group: '', label: 'Navigation', extraPerDay: 12 },
      { group: '', label: 'Panoramic roof', extraPerDay: 25 },
      { group: 'Assistance', label: 'Adaptive cruise control', extraPerDay: 18 },
    ],
    freeForDefaultDates: true,
    busyRangesDec2026: [[16, 18]],
  },
  {
    plate: 'DJ 09 ARC',
    modelSlug: 'skoda-octavia-combi',
    modelName: 'Skoda Octavia Combi',
    year: 2024,
    vin: 'TMBOCTAV024000001',
    dailyRate: 350,
    engine: '2.0 TDI 150 HP',
    transmission: 'Automatic',
    features: ['2.0 TDI 150 HP', 'Automatic', 'Heated seats', 'Navigation', 'Parking sensors', 'Adaptive cruise control'],
    featureBreakdown: [
      { group: 'Engine', label: '2.0 TDI 150 HP, diesel', extraPerDay: 20 },
      { group: 'Gearbox', label: 'Automatic', extraPerDay: 30 },
      { group: 'Comfort', label: 'Heated seats', extraPerDay: 12 },
      { group: '', label: 'Navigation', extraPerDay: 10 },
      { group: 'Assistance', label: 'Parking sensors, adaptive cruise', extraPerDay: 20 },
    ],
    freeForDefaultDates: true,
    busyRangesDec2026: [],
  },
  {
    plate: 'DJ 19 ARC',
    modelSlug: 'skoda-fabia',
    modelName: 'Skoda Fabia',
    year: 2023,
    vin: 'TMBFABIA023000001',
    dailyRate: 178,
    engine: '1.5 TSI 150 HP',
    transmission: 'Manual',
    features: ['1.5 TSI 150 HP', 'Manual', 'Rear camera'],
    featureBreakdown: [
      { group: 'Engine', label: '1.5 TSI 150 HP, petrol', extraPerDay: 0 },
      { group: 'Gearbox', label: 'Manual', extraPerDay: 0 },
      { group: 'Assistance', label: 'Rear camera', extraPerDay: 8 },
    ],
    freeForDefaultDates: true,
    busyRangesDec2026: [],
  },
]

export function plateToParam(plate: string): string {
  return encodeURIComponent(plate.replace(/\s+/g, '-').toLowerCase())
}

export function findFleetCarByParam(param: string | undefined): MockFleetCar {
  if (param) {
    const normalized = decodeURIComponent(param).replace(/-/g, ' ').trim().toLowerCase()
    const exact = MOCK_FLEET_CARS.find((c) => c.plate.toLowerCase() === normalized)
    if (exact) {
      return exact
    }
  }
  return MOCK_FLEET_CARS[1]!
}

export function findModelBySlug(slug: string | undefined): MockCarModel {
  if (slug) {
    const match = MOCK_MODELS.find((m) => m.slug === slug)
    if (match) {
      return match
    }
  }
  return MOCK_MODELS[1]!
}

export function getCarsForModel(model: MockCarModel): MockFleetCar[] {
  const realMatches = MOCK_FLEET_CARS.filter((c) => c.modelSlug === model.slug)
  if (realMatches.length > 0) {
    return realMatches
  }
  return [
    {
      plate: `DJ ${String(20 + model.name.length).slice(0, 2)} ARC`,
      modelSlug: model.slug,
      modelName: model.name,
      year: model.year,
      vin: `AR${model.slug.replace(/-/g, '').toUpperCase().slice(0, 8)}0001`,
      dailyRate: model.basePricePerDay + 10,
      engine: model.engines[0] ?? '1.0 TCe 90 HP',
      transmission: model.gears[0] ?? 'Manual',
      features: [model.engines[0] ?? '1.0 TCe 90 HP', model.gears[0] ?? 'Manual', ...model.features.slice(0, 2)],
      featureBreakdown: [
        { group: 'Engine', label: model.engines[0] ?? '1.0 TCe 90 HP', extraPerDay: 0 },
        { group: 'Gearbox', label: model.gears[0] ?? 'Manual', extraPerDay: 0 },
        { group: 'Comfort', label: model.features[0] ?? 'Standard package', extraPerDay: 10 },
      ],
      freeForDefaultDates: model.freeCount > 0,
      unavailableReason: model.unavailableUntil ? `Out until ${model.unavailableUntil}` : undefined,
      busyRangesDec2026: model.freeCount > 0 ? [[7, 9]] : [[10, 16]],
    },
  ]
}

export type CartItemMock = {
  id: string
  plate: string
  modelSlug: string
  modelName: string
  year: number
  dailyRate: number
  from: string
  to: string
  featuresSummary: string
  image?: string
  silhouette: CarBodyShape
  silhouetteColor: string
  extras: ExtraOptionName[]
}

export const INITIAL_CART_ITEMS: CartItemMock[] = [
  {
    id: 'cart-dj-02-arc',
    plate: 'DJ 02 ARC',
    modelSlug: 'dacia-logan',
    modelName: 'Dacia Logan',
    year: 2024,
    dailyRate: 223,
    from: '2026-12-12T10:00',
    to: '2026-12-15T10:00',
    featuresSummary: '1.5 dCi 115 HP, automatic, heated seats, navigation, rear camera',
    image: '/img/logan.png',
    silhouette: 'hatch',
    silhouetteColor: '#7b8a99',
    extras: ['Child seat', 'Additional driver'],
  },
  {
    id: 'cart-dj-08-arc',
    plate: 'DJ 08 ARC',
    modelSlug: 'volkswagen-golf-8',
    modelName: 'Volkswagen Golf 8',
    year: 2023,
    dailyRate: 370,
    from: '2026-12-19T09:00',
    to: '2026-12-21T09:00',
    featuresSummary: '2.0 TDI 150 HP, automatic, heated seats, navigation, panoramic roof, adaptive cruise control',
    image: '/img/golf8.png',
    silhouette: 'hatch',
    silhouetteColor: '#3b4654',
    extras: [],
  },
]

export type SavedCarMock = {
  plate: string
  modelSlug: string
  modelName: string
  featuresSummary: string
  dailyRate: number
  image?: string
  silhouette: CarBodyShape
  silhouetteColor: string
  isFree: boolean
  statusText: string
}

export const INITIAL_SAVED_CARS: SavedCarMock[] = [
  {
    plate: 'DJ 02 ARC',
    modelSlug: 'dacia-logan',
    modelName: 'Dacia Logan',
    featuresSummary: '1.5 dCi 115 HP, automatic, heated seats, navigation, rear camera',
    dailyRate: 223,
    image: '/img/logan.png',
    silhouette: 'hatch',
    silhouetteColor: '#b9862b',
    isFree: true,
    statusText: 'Free for your dates',
  },
  {
    plate: 'DJ 08 ARC',
    modelSlug: 'volkswagen-golf-8',
    modelName: 'Volkswagen Golf 8',
    featuresSummary: '2.0 TDI 150 HP, automatic, panoramic roof, adaptive cruise control',
    dailyRate: 370,
    image: '/img/golf8.png',
    silhouette: 'hatch',
    silhouetteColor: '#b9862b',
    isFree: true,
    statusText: 'Free for your dates',
  },
  {
    plate: 'DJ 03 ARC',
    modelSlug: 'dacia-duster',
    modelName: 'Dacia Duster',
    featuresSummary: '1.5 dCi 115 HP, manual, navigation, rear camera',
    dailyRate: 265,
    silhouette: 'suv',
    silhouetteColor: '#b9862b',
    isFree: false,
    statusText: 'Out until Wed 16 Dec',
  },
]

export type CustomerOrderTab = 'upcoming' | 'road' | 'past'

export type CustomerOrderItemMock = {
  plate: string
  modelSlug: string
  modelName: string
  year: number
  dateRangeShort: string
  fromLabel: string
  toLabel: string
  days: number
  dailyRate: number
  lineTotal: number
  extrasSummary: string
  bookingRef?: string
  image?: string
  silhouette: CarBodyShape
  silhouetteColor: string
}

export type CustomerOrderMock = {
  orderNumber: string
  statusLabel: 'Awaiting payment' | 'Paid' | 'On the road' | 'Returned' | 'Cancelled'
  chipTone: 'wait' | 'paid' | 'road' | 'default' | 'no'
  tab: CustomerOrderTab
  summaryLine: string
  placedAtLabel: string
  pickupName: string
  pickupFee: number
  subtotal: number
  total: number
  isPaid: boolean
  canCancel: boolean
  billingName: string
  billingAddress: string
  paidAtLabel?: string
  items: CustomerOrderItemMock[]
}

export const INITIAL_CUSTOMER_ORDERS: CustomerOrderMock[] = [
  {
    orderNumber: 'AR-2026-000147',
    statusLabel: 'Awaiting payment',
    chipTone: 'wait',
    tab: 'upcoming',
    summaryLine: 'Placed today. Pick-up at the AutoRent office.',
    placedAtLabel: 'Fri 20 Nov 2026, 11:42',
    pickupName: 'AutoRent office',
    pickupFee: 0,
    subtotal: 1504,
    total: 1504,
    isPaid: false,
    canCancel: true,
    billingName: 'Ana Popescu',
    billingAddress: 'Str. Alexandru Ioan Cuza 14, ap. 6\n200585 Craiova, Dolj, Romania',
    items: [
      {
        plate: 'DJ 02 ARC',
        modelSlug: 'dacia-logan',
        modelName: 'Dacia Logan',
        year: 2024,
        dateRangeShort: '12 to 15 Dec',
        fromLabel: 'Sat 12 Dec, 10:00',
        toLabel: 'Tue 15 Dec, 10:00',
        days: 3,
        dailyRate: 223,
        lineTotal: 764,
        extrasSummary: 'Child seat, additional driver.',
        bookingRef: 'BK-7Q2M4',
        image: '/img/logan.png',
        silhouette: 'hatch',
        silhouetteColor: '#7b8a99',
      },
      {
        plate: 'DJ 08 ARC',
        modelSlug: 'volkswagen-golf-8',
        modelName: 'Volkswagen Golf 8',
        year: 2023,
        dateRangeShort: '19 to 21 Dec',
        fromLabel: 'Sat 19 Dec, 09:00',
        toLabel: 'Mon 21 Dec, 09:00',
        days: 2,
        dailyRate: 370,
        lineTotal: 740,
        extrasSummary: 'No extras.',
        bookingRef: 'BK-9D1XA',
        image: '/img/golf8.png',
        silhouette: 'hatch',
        silhouetteColor: '#3b4654',
      },
    ],
  },
  {
    orderNumber: 'AR-2026-000131',
    statusLabel: 'Paid',
    chipTone: 'paid',
    tab: 'upcoming',
    summaryLine: 'Placed 14 Nov. Pick-up at Craiova International Airport.',
    placedAtLabel: 'Sat 14 Nov 2026, 15:10',
    pickupName: 'Craiova International Airport',
    pickupFee: 50,
    subtotal: 360,
    total: 410,
    isPaid: true,
    canCancel: true,
    billingName: 'Ana Popescu',
    billingAddress: 'Str. Alexandru Ioan Cuza 14, ap. 6\n200585 Craiova, Dolj, Romania',
    paidAtLabel: 'Sat 14 Nov 2026, 15:12, through Stripe.',
    items: [
      {
        plate: 'DJ 05 ARC',
        modelSlug: 'renault-clio',
        modelName: 'Renault Clio',
        year: 2023,
        dateRangeShort: '28 to 30 Nov',
        fromLabel: 'Sat 28 Nov, 10:00',
        toLabel: 'Mon 30 Nov, 10:00',
        days: 2,
        dailyRate: 180,
        lineTotal: 360,
        extrasSummary: 'No extras.',
        bookingRef: 'BK-4R8LP',
        silhouette: 'hatch',
        silhouetteColor: '#c2552d',
      },
    ],
  },
  {
    orderNumber: 'AR-2026-000098',
    statusLabel: 'On the road',
    chipTone: 'road',
    tab: 'road',
    summaryLine: 'Placed 2 Nov. Return to the AutoRent office by Sun 22 Nov, 10:00.',
    placedAtLabel: 'Mon 2 Nov 2026, 09:30',
    pickupName: 'AutoRent office',
    pickupFee: 0,
    subtotal: 1012,
    total: 1012,
    isPaid: true,
    canCancel: false,
    billingName: 'Ana Popescu',
    billingAddress: 'Str. Alexandru Ioan Cuza 14, ap. 6\n200585 Craiova, Dolj, Romania',
    paidAtLabel: 'Mon 2 Nov 2026, 09:33, through Stripe.',
    items: [
      {
        plate: 'DJ 03 ARC',
        modelSlug: 'dacia-duster',
        modelName: 'Dacia Duster',
        year: 2024,
        dateRangeShort: '18 to 22 Nov',
        fromLabel: 'Wed 18 Nov, 10:00',
        toLabel: 'Sun 22 Nov, 10:00',
        days: 4,
        dailyRate: 253,
        lineTotal: 1012,
        extrasSummary: 'No extras.',
        bookingRef: 'BK-5W1CN',
        silhouette: 'suv',
        silhouetteColor: '#b9862b',
      },
    ],
  },
  {
    orderNumber: 'AR-2026-000052',
    statusLabel: 'Returned',
    chipTone: 'default',
    tab: 'past',
    summaryLine: 'Placed 28 Sep. Returned 13 Oct.',
    placedAtLabel: 'Mon 28 Sep 2026, 18:20',
    pickupName: 'AutoRent office',
    pickupFee: 0,
    subtotal: 669,
    total: 669,
    isPaid: true,
    canCancel: false,
    billingName: 'Ana Popescu',
    billingAddress: 'Str. Alexandru Ioan Cuza 14, ap. 6\n200585 Craiova, Dolj, Romania',
    paidAtLabel: 'Mon 28 Sep 2026, 18:23, through Stripe.',
    items: [
      {
        plate: 'DJ 02 ARC',
        modelSlug: 'dacia-logan',
        modelName: 'Dacia Logan',
        year: 2024,
        dateRangeShort: '10 to 13 Oct',
        fromLabel: 'Sat 10 Oct, 10:00',
        toLabel: 'Tue 13 Oct, 10:00',
        days: 3,
        dailyRate: 223,
        lineTotal: 669,
        extrasSummary: 'No extras.',
        bookingRef: 'BK-3H8KT',
        image: '/img/logan.png',
        silhouette: 'hatch',
        silhouetteColor: '#7b8a99',
      },
    ],
  },
  {
    orderNumber: 'AR-2026-000040',
    statusLabel: 'Cancelled',
    chipTone: 'no',
    tab: 'past',
    summaryLine: 'Placed 3 Sep. Cancelled 4 Sep, nothing was charged.',
    placedAtLabel: 'Thu 3 Sep 2026, 12:05',
    pickupName: 'AutoRent office',
    pickupFee: 0,
    subtotal: 1040,
    total: 1040,
    isPaid: false,
    canCancel: false,
    billingName: 'Ana Popescu',
    billingAddress: 'Str. Alexandru Ioan Cuza 14, ap. 6\n200585 Craiova, Dolj, Romania',
    items: [
      {
        plate: 'DJ 09 ARC',
        modelSlug: 'skoda-octavia-combi',
        modelName: 'Skoda Octavia Combi',
        year: 2024,
        dateRangeShort: '20 to 24 Sep',
        fromLabel: 'Sun 20 Sep, 10:00',
        toLabel: 'Thu 24 Sep, 10:00',
        days: 4,
        dailyRate: 260,
        lineTotal: 1040,
        extrasSummary: 'No extras.',
        bookingRef: 'BK-1P4MZ',
        silhouette: 'estate',
        silhouetteColor: '#3b4654',
      },
    ],
  },
]

export type AdminOrderStatus = 'new' | 'paid' | 'handed' | 'returned' | 'cancelled'

export type AdminOrderMock = {
  orderNumber: string
  customer: string
  plates: string[]
  dates: string
  total: number
  payment: 'Paid' | 'Unpaid'
  status: AdminOrderStatus
}

export const INITIAL_ADMIN_ORDERS: AdminOrderMock[] = [
  { orderNumber: 'AR-2026-000147', customer: 'Ana Popescu', plates: ['DJ 02 ARC', 'DJ 08 ARC'], dates: '12 to 21 Dec', total: 1504, payment: 'Unpaid', status: 'new' },
  { orderNumber: 'AR-2026-000146', customer: 'Paul Weber', plates: ['DJ 21 ARC'], dates: '20 to 27 Nov', total: 2170, payment: 'Paid', status: 'paid' },
  { orderNumber: 'AR-2026-000139', customer: 'Radu Marin', plates: ['DJ 05 ARC'], dates: '20 to 23 Nov', total: 615, payment: 'Paid', status: 'paid' },
  { orderNumber: 'AR-2026-000131', customer: 'Ana Popescu', plates: ['DJ 05 ARC'], dates: '28 to 30 Nov', total: 410, payment: 'Paid', status: 'paid' },
  { orderNumber: 'AR-2026-000120', customer: 'Ioana Stan', plates: ['DJ 14 ARC'], dates: '16 to 20 Nov', total: 980, payment: 'Paid', status: 'handed' },
  { orderNumber: 'AR-2026-000098', customer: 'Ana Popescu', plates: ['DJ 03 ARC'], dates: '18 to 22 Nov', total: 1012, payment: 'Paid', status: 'handed' },
  { orderNumber: 'AR-2026-000091', customer: 'Mihai Ionescu', plates: ['DJ 07 ARC'], dates: '17 to 20 Nov', total: 594, payment: 'Paid', status: 'handed' },
  { orderNumber: 'AR-2026-000052', customer: 'Ana Popescu', plates: ['DJ 02 ARC'], dates: '10 to 13 Oct', total: 669, payment: 'Paid', status: 'returned' },
  { orderNumber: 'AR-2026-000040', customer: 'Ana Popescu', plates: ['DJ 09 ARC'], dates: '20 to 24 Sep', total: 1040, payment: 'Unpaid', status: 'cancelled' },
]

export type AdminFleetCarStatus = 'Available' | 'In maintenance' | 'Retired'

export type AdminFleetCarMock = {
  plate: string
  model: string
  vin: string
  fitted: string
  perDay: number
  status: AdminFleetCarStatus
}

export const INITIAL_FLEET_CARS: AdminFleetCarMock[] = [
  { plate: 'DJ 01 ARC', model: 'Dacia Logan', vin: 'UU1LOGAN024000001', fitted: '1.0 TCe, manual, parking sensors', perDay: 155, status: 'Available' },
  { plate: 'DJ 02 ARC', model: 'Dacia Logan', vin: 'UU1LOGAN024000002', fitted: '1.5 dCi, automatic, heated seats, navigation, rear camera', perDay: 223, status: 'Available' },
  { plate: 'DJ 03 ARC', model: 'Dacia Duster', vin: 'UU1DUSTR024000001', fitted: '1.5 dCi, manual, navigation, rear camera', perDay: 265, status: 'Available' },
  { plate: 'DJ 04 ARC', model: 'Dacia Duster', vin: 'UU1DUSTR024000002', fitted: '1.0 TCe, automatic, heated seats, parking sensors', perDay: 265, status: 'Available' },
  { plate: 'DJ 05 ARC', model: 'Renault Clio', vin: 'VF1CLIO5023000001', fitted: '1.0 TCe, manual, navigation', perDay: 190, status: 'Available' },
  { plate: 'DJ 08 ARC', model: 'Volkswagen Golf 8', vin: 'WVWGOLF8023000002', fitted: '2.0 TDI, automatic, heated seats, navigation, panoramic roof, adaptive cruise', perDay: 370, status: 'Available' },
  { plate: 'DJ 11 ARC', model: 'Dacia Logan', vin: 'UU1LOGAN024000003', fitted: '1.0 TCe, automatic, heated seats', perDay: 185, status: 'In maintenance' },
  { plate: 'DJ 19 ARC', model: 'Skoda Fabia', vin: 'TMBFABIA023000001', fitted: '1.5 TSI, manual, rear camera', perDay: 178, status: 'Retired' },
]

export type AdminFleetModelMock = {
  brand: string
  name: string
  year: number
  seats: number
  basePerDay: number
  cars: number
  inShop: boolean
}

export const INITIAL_FLEET_MODELS: AdminFleetModelMock[] = [
  { brand: 'Dacia', name: 'Logan', year: 2024, seats: 5, basePerDay: 150, cars: 4, inShop: true },
  { brand: 'Dacia', name: 'Duster', year: 2024, seats: 5, basePerDay: 220, cars: 2, inShop: true },
  { brand: 'Dacia', name: 'Sandero', year: 2024, seats: 5, basePerDay: 140, cars: 3, inShop: true },
  { brand: 'Renault', name: 'Clio', year: 2023, seats: 5, basePerDay: 180, cars: 2, inShop: true },
  { brand: 'Skoda', name: 'Octavia Combi', year: 2024, seats: 5, basePerDay: 260, cars: 2, inShop: true },
  { brand: 'Volkswagen', name: 'Golf 8', year: 2023, seats: 5, basePerDay: 250, cars: 2, inShop: true },
  { brand: 'Volkswagen', name: 'Passat', year: 2019, seats: 5, basePerDay: 240, cars: 0, inShop: false },
]

export const DASHBOARD_DATA = {
  dateLabel: 'Friday 20 November 2026',
  stats: [
    { label: 'Paid this month', value: '35,400 lei', sub: '61 orders' },
    { label: 'On the road now', value: '7 of 42 cars', sub: '2 due back today' },
    { label: 'Awaiting payment', value: '4 orders', sub: '5,210 lei not yet paid' },
    { label: 'In maintenance', value: '2 cars', sub: 'DJ 11 ARC, DJ 23 ARC' },
  ],
  weeklyBars: [
    { amount: '8.1k', height: '46%', date: '28 Sep' },
    { amount: '9.4k', height: '54%', date: '5 Oct' },
    { amount: '11.2k', height: '64%', date: '12 Oct' },
    { amount: '10.3k', height: '59%', date: '19 Oct' },
    { amount: '12.9k', height: '74%', date: '26 Oct' },
    { amount: '14.6k', height: '84%', date: '2 Nov' },
    { amount: '13.1k', height: '75%', date: '9 Nov' },
    { amount: '7.7k', height: '44%', date: '16 Nov' },
  ],
  counterToday: [
    { time: '10:00', action: 'Hand over', plate: 'DJ 05 ARC', customer: 'Radu Marin' },
    { time: '10:00', action: 'Return of', plate: 'DJ 14 ARC', customer: 'Ioana Stan' },
    { time: '14:30', action: 'Airport hand-over', plate: 'DJ 21 ARC', customer: 'Paul Weber' },
    { time: '18:00', action: 'Return of', plate: 'DJ 07 ARC', customer: 'Mihai Ionescu' },
  ],
  topModels: [
    { model: 'Dacia Duster', rentals: 14, days: 52, paid: '12,480 lei', rating: '4.8' },
    { model: 'Volkswagen Golf 8', rentals: 9, days: 27, paid: '8,910 lei', rating: '4.9' },
    { model: 'Dacia Logan', rentals: 13, days: 41, paid: '7,650 lei', rating: '4.6' },
    { model: 'Skoda Octavia Combi', rentals: 6, days: 19, paid: '5,720 lei', rating: '4.7' },
  ],
}
