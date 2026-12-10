import { useEffect, useMemo } from 'react'
import L, { type LatLngExpression, type LatLngTuple } from 'leaflet'
import { MapContainer, Marker, Polyline, TileLayer, Tooltip, useMap, useMapEvents } from 'react-leaflet'
import 'leaflet/dist/leaflet.css'
import type { GeoPointDto } from '../api/types'

export const LVIV_CENTER: LatLngTuple = [49.8419, 24.0315]

const TILE_URL = 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png'
const ATTRIBUTION = '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'

function emojiIcon(emoji: string, variant: string) {
  return L.divIcon({
    className: 'map-pin-wrap',
    html: `<div class="map-pin map-pin-${variant}"><span>${emoji}</span></div>`,
    iconSize: [40, 40],
    iconAnchor: [20, 20],
    tooltipAnchor: [0, -22]
  })
}

export const restaurantIcon = emojiIcon('🍽️', 'restaurant')
export const homeIcon = emojiIcon('🏠', 'home')
export const pinIcon = emojiIcon('📍', 'home')

const vehicleEmoji: Record<string, string> = { Bicycle: '🚲', Scooter: '🛵', Car: '🚗' }
export const courierIcon = (vehicle: string) => emojiIcon(vehicleEmoji[vehicle] ?? '🛵', 'courier')

export const toLatLng = (p: GeoPointDto): LatLngTuple => [p.latitude, p.longitude]

function FitBounds({ points }: { points: LatLngTuple[] }) {
  const map = useMap()
  const key = points.map(p => p.join(',')).join('|')
  useEffect(() => {
    if (points.length === 0) return
    if (points.length === 1) map.setView(points[0], 15)
    else map.fitBounds(L.latLngBounds(points), { padding: [40, 40], maxZoom: 16 })
  }, [key])
  return null
}

interface TrackingMapProps {
  restaurant: GeoPointDto & { name: string }
  destination: (GeoPointDto & { name: string }) | null
  route: GeoPointDto[]
  traveled: GeoPointDto[]
  courier: (GeoPointDto & { name: string; vehicle: string }) | null
}

export function TrackingMap({ restaurant, destination, route, traveled, courier }: TrackingMapProps) {
  const routeLine = useMemo(() => route.map(toLatLng), [route])
  const traveledLine = useMemo(() => traveled.map(toLatLng), [traveled])
  const bounds = useMemo(() => {
    const points: LatLngTuple[] = [toLatLng(restaurant)]
    if (destination) points.push(toLatLng(destination))
    return points
  }, [restaurant.latitude, restaurant.longitude, destination?.latitude, destination?.longitude])

  return (
    <MapContainer className="map" center={toLatLng(restaurant) as LatLngExpression} zoom={14} scrollWheelZoom={false}>
      <TileLayer url={TILE_URL} attribution={ATTRIBUTION} />
      <FitBounds points={bounds} />
      {routeLine.length > 1 && <Polyline positions={routeLine} pathOptions={{ color: '#d9480f', weight: 5, opacity: 0.35, dashArray: '8 10' }} />}
      {traveledLine.length > 1 && <Polyline positions={traveledLine} pathOptions={{ color: '#d9480f', weight: 5, opacity: 0.9 }} />}
      <Marker position={toLatLng(restaurant)} icon={restaurantIcon}>
        <Tooltip>{restaurant.name}</Tooltip>
      </Marker>
      {destination && (
        <Marker position={toLatLng(destination)} icon={homeIcon}>
          <Tooltip>{destination.name || 'Адреса доставки'}</Tooltip>
        </Marker>
      )}
      {courier && (
        <Marker position={toLatLng(courier)} icon={courierIcon(courier.vehicle)} zIndexOffset={1000}>
          <Tooltip permanent direction="top">{courier.name}</Tooltip>
        </Marker>
      )}
    </MapContainer>
  )
}

function ClickHandler({ onPick }: { onPick: (p: GeoPointDto) => void }) {
  useMapEvents({
    click: e => onPick({ latitude: Number(e.latlng.lat.toFixed(6)), longitude: Number(e.latlng.lng.toFixed(6)) })
  })
  return null
}

function Recenter({ point }: { point: LatLngTuple }) {
  const map = useMap()
  useEffect(() => {
    if (!map.getBounds().contains(point)) map.setView(point, map.getZoom())
  }, [point[0], point[1]])
  return null
}

export function LocationPicker({ value, onChange }: { value: GeoPointDto; onChange: (p: GeoPointDto) => void }) {
  const position = toLatLng(value)
  return (
    <MapContainer className="map map-picker" center={position} zoom={14} scrollWheelZoom>
      <TileLayer url={TILE_URL} attribution={ATTRIBUTION} />
      <ClickHandler onPick={onChange} />
      <Recenter point={position} />
      <Marker
        position={position}
        icon={pinIcon}
        draggable
        eventHandlers={{
          dragend: e => {
            const p = (e.target as L.Marker).getLatLng()
            onChange({ latitude: Number(p.lat.toFixed(6)), longitude: Number(p.lng.toFixed(6)) })
          }
        }}
      />
    </MapContainer>
  )
}
