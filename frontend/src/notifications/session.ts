import { createContext, useContext } from 'react'

export interface NotificationState {
  borrowingUnread: number
  donationsUnread: number
  exchangesUnread: number
  messagesUnread: number
  revision: number
}

export const NotificationContext = createContext<NotificationState>({
  borrowingUnread: 0, donationsUnread: 0, exchangesUnread: 0, messagesUnread: 0, revision: 0,
})

export function useNotifications() { return useContext(NotificationContext) }
